using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Download;
using NzbDrone.Core.Download.TrackedDownloads;
using NzbDrone.Core.MediaFiles.EpisodeImport.Aggregation;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.MediaFiles.EpisodeImport
{
    public interface IMakeImportDecision
    {
        List<ImportDecision> GetImportDecisions(List<string> videoFiles, Game series);
        List<ImportDecision> GetImportDecisions(List<string> videoFiles, Game series, bool filterExistingFiles);
        List<ImportDecision> GetImportDecisions(List<string> videoFiles, Game series, DownloadClientItem downloadClientItem, ParsedContentInfo downloadClientItemInfo, ParsedContentInfo folderInfo, bool sceneSource);
        List<ImportDecision> GetImportDecisions(List<string> videoFiles, Game series, DownloadClientItem downloadClientItem, ParsedContentInfo downloadClientItemInfo, ParsedContentInfo folderInfo, bool sceneSource, bool filterExistingFiles);
        ImportDecision GetDecision(LocalContent localContent, DownloadClientItem downloadClientItem);
    }

    public class ImportDecisionMaker : IMakeImportDecision
    {
        private readonly IEnumerable<IImportDecisionEngineSpecification> _specifications;
        private readonly IMediaFileService _mediaFileService;
        private readonly IAggregationService _aggregationService;
        private readonly IDiskProvider _diskProvider;
        private readonly IDetectSample _detectSample;
        private readonly ITrackedDownloadService _trackedDownloadService;
        private readonly ILocalEpisodeCustomFormatCalculationService _formatCalculator;
        private readonly Logger _logger;

        public ImportDecisionMaker(IEnumerable<IImportDecisionEngineSpecification> specifications,
                                   IMediaFileService mediaFileService,
                                   IAggregationService aggregationService,
                                   IDiskProvider diskProvider,
                                   IDetectSample detectSample,
                                   ITrackedDownloadService trackedDownloadService,
                                   ILocalEpisodeCustomFormatCalculationService formatCalculator,
                                   Logger logger)
        {
            _specifications = specifications;
            _mediaFileService = mediaFileService;
            _aggregationService = aggregationService;
            _diskProvider = diskProvider;
            _detectSample = detectSample;
            _trackedDownloadService = trackedDownloadService;
            _formatCalculator = formatCalculator;
            _logger = logger;
        }

        public List<ImportDecision> GetImportDecisions(List<string> videoFiles, Game series)
        {
            return GetImportDecisions(videoFiles, series, false);
        }

        public List<ImportDecision> GetImportDecisions(List<string> videoFiles, Game series, bool filterExistingFiles)
        {
            return GetImportDecisions(videoFiles, series, null, null, null, false, filterExistingFiles);
        }

        public List<ImportDecision> GetImportDecisions(List<string> videoFiles, Game series, DownloadClientItem downloadClientItem, ParsedContentInfo downloadClientItemInfo, ParsedContentInfo folderInfo, bool sceneSource)
        {
            return GetImportDecisions(videoFiles, series, downloadClientItem, downloadClientItemInfo, folderInfo, sceneSource, true);
        }

        public List<ImportDecision> GetImportDecisions(List<string> videoFiles, Game series, DownloadClientItem downloadClientItem, ParsedContentInfo downloadClientItemInfo, ParsedContentInfo folderInfo, bool sceneSource, bool filterExistingFiles)
        {
            var newFiles = filterExistingFiles ? _mediaFileService.FilterExistingFiles(videoFiles.ToList(), series) : videoFiles.ToList();

            _logger.Debug("Analyzing {0}/{1} files.", newFiles.Count, videoFiles.Count);

            // If not importing from a scene source (series folder for example), then assume all files are not samples
            // to avoid using media info on every file needlessly (especially if Analyse Media Files is disabled).
            var nonSampleVideoFileCount = sceneSource ? GetNonSampleVideoFileCount(newFiles, series) : videoFiles.Count;

            var decisions = new List<ImportDecision>();

            foreach (var file in newFiles)
            {
                var localContent = new LocalContent
                {
                    Game = series,
                    DownloadClientContentInfo = downloadClientItemInfo,
                    DownloadItem = downloadClientItem,
                    FolderContentInfo = folderInfo,
                    Path = file,
                    SceneSource = sceneSource,
                    ExistingFile = series.Path.IsParentPath(file),
                    OtherVideoFiles = nonSampleVideoFileCount > 1
                };

                decisions.AddIfNotNull(GetDecision(localContent, downloadClientItem, nonSampleVideoFileCount > 1));
            }

            return decisions;
        }

        public ImportDecision GetDecision(LocalContent localContent, DownloadClientItem downloadClientItem)
        {
            var reasons = _specifications.Select(c => EvaluateSpec(c, localContent, downloadClientItem))
                                         .Where(c => c != null);

            return new ImportDecision(localContent, reasons.ToArray());
        }

        private ImportDecision GetDecision(LocalContent localContent, DownloadClientItem downloadClientItem, bool otherFiles)
        {
            ImportDecision decision = null;

            try
            {
                var fileContentInfo = Parser.Parser.ParsePath(localContent.Path);

                localContent.FileContentInfo = fileContentInfo;
                localContent.Size = _diskProvider.GetFileSize(localContent.Path);
                localContent.ReleaseType = localContent.DownloadClientContentInfo?.ReleaseType ??
                                           localContent.FolderContentInfo?.ReleaseType ??
                                           localContent.FileContentInfo?.ReleaseType ??
                                           ReleaseType.Unknown;

                _aggregationService.Augment(localContent, downloadClientItem);

                if (localContent.Contents.Empty())
                {
                    if (IsPartialSeason(localContent))
                    {
                        decision = new ImportDecision(localContent, new ImportRejection(ImportRejectionReason.PartialSeason, "Partial season packs are not supported"));
                    }
                    else if (IsSeasonExtra(localContent))
                    {
                        decision = new ImportDecision(localContent, new ImportRejection(ImportRejectionReason.SeasonExtra, "Extras are not supported"));
                    }
                    else
                    {
                        decision = new ImportDecision(localContent, new ImportRejection(ImportRejectionReason.InvalidSeasonOrEpisode, "Invalid season or episode"));
                    }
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

                    _formatCalculator.UpdateEpisodeCustomFormats(localContent);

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

        private int GetNonSampleVideoFileCount(List<string> videoFiles, Game series)
        {
            return videoFiles.Count(file =>
            {
                var sample = _detectSample.IsSample(series, file);

                if (sample == DetectSampleResult.Sample)
                {
                    return false;
                }

                return true;
            });
        }

        private bool IsPartialSeason(LocalContent localContent)
        {
            var downloadClientContentInfo = localContent.DownloadClientContentInfo;
            var folderContentInfo = localContent.FolderContentInfo;
            var fileContentInfo = localContent.FileContentInfo;

            if (downloadClientContentInfo != null && downloadClientContentInfo.IsPartialPort)
            {
                return true;
            }

            if (folderContentInfo != null && folderContentInfo.IsPartialPort)
            {
                return true;
            }

            if (fileContentInfo != null && fileContentInfo.IsPartialPort)
            {
                return true;
            }

            return false;
        }

        private bool IsSeasonExtra(LocalContent localContent)
        {
            var downloadClientContentInfo = localContent.DownloadClientContentInfo;
            var folderContentInfo = localContent.FolderContentInfo;
            var fileContentInfo = localContent.FileContentInfo;

            if (downloadClientContentInfo != null && downloadClientContentInfo.IsPortExtra)
            {
                return true;
            }

            if (folderContentInfo != null && folderContentInfo.IsPortExtra)
            {
                return true;
            }

            if (fileContentInfo != null && fileContentInfo.IsPortExtra)
            {
                return true;
            }

            return false;
        }
    }
}
