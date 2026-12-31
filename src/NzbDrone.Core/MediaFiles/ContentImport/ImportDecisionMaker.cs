using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Download;
using NzbDrone.Core.Download.TrackedDownloads;
using NzbDrone.Core.MediaFiles.ContentImport.Aggregation;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Platforms;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.MediaFiles.ContentImport
{
    public interface IMakeImportDecision
    {
        List<ImportDecision> GetImportDecisions(List<string> paths, Game game);
        List<ImportDecision> GetImportDecisions(List<string> paths, Game game, bool filterExistingFiles);
        List<ImportDecision> GetImportDecisions(List<string> paths, Game game, DownloadClientItem downloadClientItem, ParsedContentInfo downloadClientItemInfo, ParsedContentInfo folderInfo, bool sceneSource);
        List<ImportDecision> GetImportDecisions(List<string> paths, Game game, DownloadClientItem downloadClientItem, ParsedContentInfo downloadClientItemInfo, ParsedContentInfo folderInfo, bool sceneSource, bool filterExistingFiles);
        ImportDecision GetDecision(LocalContent localContent, DownloadClientItem downloadClientItem);
    }

    public class ImportDecisionMaker : IMakeImportDecision
    {
        private readonly IEnumerable<IImportDecisionEngineSpecification> _specifications;
        private readonly IMediaFileService _mediaFileService;
        private readonly IAggregationService _aggregationService;
        private readonly IDiskProvider _diskProvider;
        private readonly IDiskElementService _diskElementService;
        private readonly IRejectedFileExtensionService _rejectedFileExtensionService;
        private readonly IPlatformService _platformService;
        private readonly ITrackedDownloadService _trackedDownloadService;
        private readonly ILocalContentCustomFormatCalculationService _formatCalculator;
        private readonly Logger _logger;

        public ImportDecisionMaker(IEnumerable<IImportDecisionEngineSpecification> specifications,
                                   IMediaFileService mediaFileService,
                                   IAggregationService aggregationService,
                                   IDiskProvider diskProvider,
                                   IDiskElementService diskElementService,
                                   IRejectedFileExtensionService rejectedFileExtensionService,
                                   IPlatformService platformService,
                                   ITrackedDownloadService trackedDownloadService,
                                   ILocalContentCustomFormatCalculationService formatCalculator,
                                   Logger logger)
        {
            _specifications = specifications;
            _mediaFileService = mediaFileService;
            _aggregationService = aggregationService;
            _diskProvider = diskProvider;
            _diskElementService = diskElementService;
            _rejectedFileExtensionService = rejectedFileExtensionService;
            _platformService = platformService;
            _trackedDownloadService = trackedDownloadService;
            _formatCalculator = formatCalculator;
            _logger = logger;
        }

        public List<ImportDecision> GetImportDecisions(List<string> paths, Game game)
        {
            return GetImportDecisions(paths, game, false);
        }

        public List<ImportDecision> GetImportDecisions(List<string> paths, Game game, bool filterExistingFiles)
        {
            return GetImportDecisions(paths, game, null, null, null, false, filterExistingFiles);
        }

        public List<ImportDecision> GetImportDecisions(List<string> paths, Game game, DownloadClientItem downloadClientItem, ParsedContentInfo downloadClientItemInfo, ParsedContentInfo folderInfo, bool sceneSource)
        {
            return GetImportDecisions(paths, game, downloadClientItem, downloadClientItemInfo, folderInfo, sceneSource, true);
        }

        public List<ImportDecision> GetImportDecisions(List<string> paths, Game game, DownloadClientItem downloadClientItem, ParsedContentInfo downloadClientItemInfo, ParsedContentInfo folderInfo, bool sceneSource, bool filterExistingFiles)
        {
            var newFiles = filterExistingFiles ? _mediaFileService.FilterExistingFiles(paths.ToList(), game) : paths.ToList();

            _logger.Debug("Analyzing {0}/{1} files.", newFiles.Count, paths.Count);

            var decisions = new List<ImportDecision>();

            foreach (var file in newFiles)
            {
                var localContent = new LocalContent
                {
                    Game = game,
                    DownloadClientContentInfo = downloadClientItemInfo,
                    DownloadItem = downloadClientItem,
                    FolderContentInfo = folderInfo,
                    Path = file,
                    SceneSource = sceneSource,
                    ExistingFile = game.Path.IsParentPath(file)
                };

                decisions.AddIfNotNull(MakeDecision(localContent, downloadClientItem));
            }

            return decisions;
        }

        public ImportDecision GetDecision(LocalContent localContent, DownloadClientItem downloadClientItem)
        {
            return new ImportDecision(localContent, GetElementRejections(localContent)
                .Concat(_specifications.Select(c => EvaluateSpec(c, localContent, downloadClientItem)))
                .Where(c => c != null)
                .ToArray());
        }

        // The platform is known for sure only once the Content is: the element is read again with it
        private List<ImportRejection> GetElementRejections(LocalContent localContent)
        {
            var platform = localContent.Contents.Empty() ? null : _platformService.GetById(localContent.Contents.First().PlatformId);
            var path = localContent.Path;
            var element = _diskElementService.Find(path, platform?.Key ?? localContent.FileContentInfo?.PlatformKey);

            localContent.Path = element.Path;
            localContent.IsFolder = element.IsFolder;

            var rejections = new List<ImportRejection>();

            if (!localContent.ExistingFile && element.Rejection?.Reason != ImportRejectionReason.GameFolder)
            {
                // All the files of a download, not only the one that is the game
                var files = _diskProvider.FolderExists(path) ? _diskProvider.GetFiles(path, true) : [path];

                rejections.AddIfNotNull(_rejectedFileExtensionService.GetRejection(files, platform));
            }

            rejections.AddIfNotNull(element.Rejection);

            if (element.Rejection == null)
            {
                localContent.Size = _diskProvider.GetElementSize(element.Path);
            }

            return rejections;
        }

        private ImportDecision MakeDecision(LocalContent localContent, DownloadClientItem downloadClientItem)
        {
            ImportDecision decision = null;

            try
            {
                localContent.IsFolder = _diskProvider.FolderExists(localContent.Path);
                localContent.FileContentInfo = Parser.Parser.ParsePath(localContent.Path, localContent.IsFolder);
                localContent.Size = _diskProvider.GetElementSize(localContent.Path);

                _aggregationService.Augment(localContent, downloadClientItem);

                if (localContent.Contents.Empty())
                {
                    var rejections = GetElementRejections(localContent);
                    rejections.Add(new ImportRejection(ImportRejectionReason.InvalidPortOrContent, "Invalid port or content"));

                    decision = new ImportDecision(localContent, rejections.ToArray());
                }
                else
                {
                    if (downloadClientItem?.DownloadId.IsNotNullOrWhiteSpace() == true)
                    {
                        var trackedDownload = _trackedDownloadService.Find(downloadClientItem.DownloadId);

                        if (trackedDownload?.RemoteContent?.Release?.IndexerFlags != null)
                        {
                            localContent.IndexerFlags = trackedDownload.RemoteContent.Release.IndexerFlags;
                        }
                    }

                    _formatCalculator.UpdateContentCustomFormats(localContent);

                    decision = GetDecision(localContent, downloadClientItem);
                }
            }
            catch (AugmentingFailedException)
            {
                decision = new ImportDecision(localContent, new ImportRejection(ImportRejectionReason.UnableToParse, "Unable to parse file"));
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Couldn't import file. {0}", localContent.Path);

                decision = new ImportDecision(localContent, new ImportRejection(ImportRejectionReason.Error, "Unexpected error processing file"));
            }

            if (decision == null)
            {
                _logger.Error("Unable to make a decision on {0}", localContent.Path);
            }
            else if (decision.Rejections.Any())
            {
                _logger.Debug("File rejected for the following reasons: {0}", string.Join(", ", decision.Rejections));
            }
            else
            {
                _logger.Debug("File accepted");
            }

            return decision;
        }

        private ImportRejection EvaluateSpec(IImportDecisionEngineSpecification spec, LocalContent localContent, DownloadClientItem downloadClientItem)
        {
            try
            {
                var result = spec.IsSatisfiedBy(localContent, downloadClientItem);

                if (!result.Accepted)
                {
                    return new ImportRejection(result.Reason, result.Message);
                }
            }
            catch (Exception e)
            {
                // e.Data.Add("report", remoteContent.Report.ToJson());
                // e.Data.Add("parsed", remoteContent.ParsedContentInfo.ToJson());
                _logger.Error(e, "Couldn't evaluate decision on {0}", localContent.Path);
                return new ImportRejection(ImportRejectionReason.DecisionError, $"{spec.GetType().Name}: {e.Message}");
            }

            return null;
        }
    }
}
