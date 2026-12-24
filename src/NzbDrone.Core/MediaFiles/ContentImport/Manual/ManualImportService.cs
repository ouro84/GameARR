using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Instrumentation.Extensions;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.Download;
using NzbDrone.Core.Download.TrackedDownloads;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles.ContentImport.Aggregation;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.MediaFiles.ContentImport.Manual
{
    public interface IManualImportService
    {
        List<ManualImportItem> GetMediaFiles(int gameId, int? platformId);
        List<ManualImportItem> GetMediaFiles(string path, string downloadId, int? gameId, bool filterExistingFiles);
        ManualImportItem ReprocessItem(string path, string downloadId, int gameId, int? platformId, List<int> contentIds, string releaseGroup, QualityModel quality, List<Language> languages, int indexerFlags, ReleaseType releaseType);
    }

    public class ManualImportService : IExecute<ManualImportCommand>, IManualImportService
    {
        private readonly IDiskProvider _diskProvider;
        private readonly IParsingService _parsingService;
        private readonly IDiskScanService _diskScanService;
        private readonly IMakeImportDecision _importDecisionMaker;
        private readonly IGameService _gameService;
        private readonly IContentService _contentService;
        private readonly IImportApprovedContents _importApprovedContents;
        private readonly IAggregationService _aggregationService;
        private readonly ITrackedDownloadService _trackedDownloadService;
        private readonly IDownloadedContentsImportService _downloadedContentsImportService;
        private readonly IMediaFileService _mediaFileService;
        private readonly ICustomFormatCalculationService _formatCalculator;
        private readonly ILocalContentCustomFormatCalculationService _localContentFormatCalculator;
        private readonly IEventAggregator _eventAggregator;
        private readonly Logger _logger;

        public ManualImportService(IDiskProvider diskProvider,
                                   IParsingService parsingService,
                                   IDiskScanService diskScanService,
                                   IMakeImportDecision importDecisionMaker,
                                   IGameService gameService,
                                   IContentService contentService,
                                   IAggregationService aggregationService,
                                   IImportApprovedContents importApprovedContents,
                                   ITrackedDownloadService trackedDownloadService,
                                   IDownloadedContentsImportService downloadedContentsImportService,
                                   IMediaFileService mediaFileService,
                                   ILocalContentCustomFormatCalculationService localContentFormatCalculator,
                                   ICustomFormatCalculationService formatCalculator,
                                   IEventAggregator eventAggregator,
                                   Logger logger)
        {
            _diskProvider = diskProvider;
            _parsingService = parsingService;
            _diskScanService = diskScanService;
            _importDecisionMaker = importDecisionMaker;
            _gameService = gameService;
            _contentService = contentService;
            _aggregationService = aggregationService;
            _importApprovedContents = importApprovedContents;
            _trackedDownloadService = trackedDownloadService;
            _downloadedContentsImportService = downloadedContentsImportService;
            _mediaFileService = mediaFileService;
            _localContentFormatCalculator = localContentFormatCalculator;
            _formatCalculator = formatCalculator;
            _eventAggregator = eventAggregator;
            _logger = logger;
        }

        public List<ManualImportItem> GetMediaFiles(int gameId, int? platformId)
        {
            var game = _gameService.GetGame(gameId);
            var directoryInfo = new DirectoryInfo(game.Path);
            var gameFiles = platformId.HasValue ? _mediaFileService.GetFilesByPort(gameId, platformId.Value) : _mediaFileService.GetFilesByGame(gameId);
            var contents = _contentService.GetContentByGame(game.Id);

            var items = gameFiles.Select(contentFile => MapItem(contentFile, game, directoryInfo.Name, contents)).ToList();

            if (!platformId.HasValue && directoryInfo.Exists)
            {
                var mediaFiles = _diskScanService.FilterPaths(game.Path, _diskScanService.GetVideoFiles(game.Path)).ToList();
                var unmappedFiles = MediaFileService.FilterExistingFiles(mediaFiles, gameFiles, game);

                items.AddRange(unmappedFiles.Select(file =>
                    new ManualImportItem
                    {
                        Path = Path.Combine(game.Path, file),
                        FolderName = directoryInfo.Name,
                        RelativePath = game.Path.GetRelativePath(file),
                        Name = Path.GetFileNameWithoutExtension(file),
                        Game = game,
                        PlatformId = null,
                        Contents = new List<Content>(),
                        ReleaseGroup = null,
                        Quality = new QualityModel(Quality.Unknown),
                        Languages = new List<Language> { Language.Unknown },
                        Size = _diskProvider.GetFileSize(file),
                        Rejections = Enumerable.Empty<ImportRejection>()
                    }));
            }

            return items;
        }

        public List<ManualImportItem> GetMediaFiles(string path, string downloadId, int? gameId, bool filterExistingFiles)
        {
            if (downloadId.IsNotNullOrWhiteSpace())
            {
                var trackedDownload = _trackedDownloadService.Find(downloadId);

                if (trackedDownload?.ImportItem == null)
                {
                    return new List<ManualImportItem>();
                }

                path = trackedDownload.ImportItem.OutputPath.FullPath;
            }

            if (!_diskProvider.FolderExists(path))
            {
                if (!_diskProvider.FileExists(path))
                {
                    return new List<ManualImportItem>();
                }

                var rootFolder = Path.GetDirectoryName(path);
                return new List<ManualImportItem> { ProcessFile(rootFolder, rootFolder, path, downloadId) };
            }

            return ProcessFolder(path, path, downloadId, gameId, filterExistingFiles);
        }

        public ManualImportItem ReprocessItem(string path, string downloadId, int gameId, int? platformId, List<int> contentIds, string releaseGroup, QualityModel quality, List<Language> languages, int indexerFlags, ReleaseType releaseType)
        {
            var rootFolder = Path.GetDirectoryName(path);
            var game = _gameService.GetGame(gameId);

            var languageParse = LanguageParser.ParseLanguages(path);

            if (languageParse.Count <= 1 && languageParse.First() == Language.Unknown && game != null)
            {
                languageParse = new List<Language> { game.OriginalLanguage };
                _logger.Debug("Language couldn't be parsed from release, falling back to game original language: {0}", game.OriginalLanguage.Name);
            }

            if (contentIds.Any())
            {
                var downloadClientItem = GetTrackedDownload(downloadId)?.DownloadItem;
                var contents = _contentService.GetContents(contentIds);
                var finalReleaseGroup = releaseGroup ?? Parser.ReleaseGroupParser.ParseReleaseGroup(path);
                var finalQuality = quality.Quality == Quality.Unknown ? QualityParser.ParseQuality(path) : quality;
                var finalLanguages =
                    languages?.Count <= 1 && (languages?.SingleOrDefault() ?? Language.Unknown) == Language.Unknown
                        ? languageParse
                        : languages;

                var localContent = new LocalContent();
                localContent.Game = game;
                localContent.Contents = contents;
                localContent.FileContentInfo = Parser.Parser.ParsePath(path);
                localContent.DownloadClientContentInfo = downloadClientItem == null ? null : Parser.Parser.ParseTitle(downloadClientItem.Title);
                localContent.DownloadItem = downloadClientItem;
                localContent.Path = path;
                localContent.SceneSource = SceneSource(game, rootFolder);
                localContent.ExistingFile = game.Path.IsParentPath(path);
                localContent.Size = _diskProvider.GetFileSize(path);
                localContent.ReleaseGroup = finalReleaseGroup;
                localContent.Languages = finalLanguages;
                localContent.Quality = finalQuality;
                localContent.IndexerFlags = (IndexerFlags)indexerFlags;
                localContent.ReleaseType = releaseType;

                _localContentFormatCalculator.UpdateContentCustomFormats(localContent);

                // Augment content file so imported files have all additional information an automatic import would
                localContent = _aggregationService.Augment(localContent, downloadClientItem);

                // Reapply the user-chosen values.
                localContent.Game = game;
                localContent.Contents = contents;
                localContent.ReleaseGroup = finalReleaseGroup;
                localContent.Quality = finalQuality;
                localContent.Languages = finalLanguages;
                localContent.IndexerFlags = (IndexerFlags)indexerFlags;
                localContent.ReleaseType = releaseType;

                var decision = _importDecisionMaker.GetDecision(localContent, downloadClientItem);

                // The user picked the contents, so the port no longer has to come from the file name
                var rejections = decision.Rejections.Where(r => r.Reason != ImportRejectionReason.MultiPort).ToArray();

                return MapItem(new ImportDecision(localContent, rejections), rootFolder, downloadId, null);
            }

            // This case will happen if the user selected a port, but didn't select the contents in the port then changed the language or quality.
            // Instead of overriding their port selection let it persist and reject it with an appropriate error.

            if (platformId.HasValue)
            {
                var downloadClientItem = GetTrackedDownload(downloadId)?.DownloadItem;

                var localContent = new LocalContent
                {
                    Game = game,
                    Contents = new List<Content>(),
                    FileContentInfo = Parser.Parser.ParsePath(path),
                    DownloadClientContentInfo = downloadClientItem == null
                        ? null
                        : Parser.Parser.ParseTitle(downloadClientItem.Title),
                    DownloadItem = downloadClientItem,
                    Path = path,
                    SceneSource = SceneSource(game, rootFolder),
                    ExistingFile = game.Path.IsParentPath(path),
                    Size = _diskProvider.GetFileSize(path),
                    ReleaseGroup = releaseGroup ?? Parser.ReleaseGroupParser.ParseReleaseGroup(path),
                    Languages = languages?.Count <= 1 && (languages?.SingleOrDefault() ?? Language.Unknown) == Language.Unknown ? LanguageParser.ParseLanguages(path) : languages,
                    Quality = quality.Quality == Quality.Unknown ? QualityParser.ParseQuality(path) : quality,
                    IndexerFlags = (IndexerFlags)indexerFlags,
                    ReleaseType = releaseType
                };

                return MapItem(new ImportDecision(localContent, new ImportRejection(ImportRejectionReason.NoContents, "Episodes not selected")), rootFolder, downloadId, null);
            }

            return ProcessFile(rootFolder, rootFolder, path, downloadId, game);
        }

        private List<ManualImportItem> ProcessFolder(string rootFolder, string baseFolder, string downloadId, int? gameId, bool filterExistingFiles)
        {
            DownloadClientItem downloadClientItem = null;
            Game game = null;

            var directoryInfo = new DirectoryInfo(baseFolder);

            if (gameId.HasValue)
            {
                game = _gameService.GetGame(gameId.Value);
            }
            else
            {
                game = _parsingService.GetGame(directoryInfo.Name);
            }

            if (downloadId.IsNotNullOrWhiteSpace())
            {
                var trackedDownload = _trackedDownloadService.Find(downloadId);
                downloadClientItem = trackedDownload.DownloadItem;

                if (game == null)
                {
                    game = trackedDownload.RemoteContent?.Game;
                }
            }

            if (game == null)
            {
                // Filter paths based on the rootFolder, so files in subfolders that should be ignored are ignored.
                // It will lead to some extra directories being checked for files, but it saves the processing of them and is cleaner than
                // teaching FilterPaths to know whether it's processing a file or a folder and changing it's filtering based on that.

                // If the game is unknown for the directory and there are more than 100 files in the folder don't process the items before returning.
                var files = _diskScanService.FilterPaths(rootFolder, _diskScanService.GetVideoFiles(baseFolder, false));

                if (files.Count > 100)
                {
                    _logger.Warn("Unable to determine game from folder name and found more than 100 files. Skipping parsing");
                    return ProcessDownloadDirectory(rootFolder, files);
                }

                var subfolders = _diskScanService.FilterPaths(rootFolder, _diskProvider.GetDirectories(baseFolder));

                var processedFiles = files.Select(file => ProcessFile(rootFolder, baseFolder, file, downloadId));
                var processedFolders = subfolders.SelectMany(subfolder => ProcessFolder(rootFolder, subfolder, downloadId, null, filterExistingFiles));

                return processedFiles.Concat(processedFolders).Where(i => i != null).ToList();
            }

            var downloadClientItemInfo = downloadClientItem == null ? null : Parser.Parser.ParseTitle(downloadClientItem.Title);
            var folderInfo = Parser.Parser.ParseTitle(directoryInfo.Name);
            var gameFiles = _diskScanService.FilterPaths(rootFolder, _diskScanService.GetVideoFiles(baseFolder).ToList());
            var decisions = _importDecisionMaker.GetImportDecisions(gameFiles, game, downloadClientItem, downloadClientItemInfo, folderInfo, SceneSource(game, baseFolder), filterExistingFiles);

            return decisions.Select(decision => MapItem(decision, rootFolder, downloadId, directoryInfo.Name)).ToList();
        }

        private ManualImportItem ProcessFile(string rootFolder, string baseFolder, string file, string downloadId, Game game = null)
        {
            try
            {
                var trackedDownload = GetTrackedDownload(downloadId);
                var relativeFile = baseFolder.GetRelativePath(file);

                var candidateMatches = new List<List<Game>>();

                if (game == null)
                {
                    var folderMatch = _parsingService.GetGameMatch(relativeFile.Split('\\', '/')[0]);
                    game = folderMatch.Game;
                    candidateMatches.Add(folderMatch.AmbiguousGames);
                }

                if (game == null)
                {
                    var fileMatch = _parsingService.GetGameMatch(relativeFile);
                    game = fileMatch.Game;
                    candidateMatches.Add(fileMatch.AmbiguousGames);
                }

                if (trackedDownload != null && game == null)
                {
                    game = trackedDownload?.RemoteContent?.Game;
                }

                if (game == null)
                {
                    var relativeParseInfo = Parser.Parser.ParsePath(relativeFile);

                    if (relativeParseInfo != null)
                    {
                        var titleMatches = _gameService.FindAllByTitle(relativeParseInfo.GameTitle);

                        if (titleMatches.Count == 1)
                        {
                            game = titleMatches.First();
                        }

                        candidateMatches.Add(titleMatches);
                    }
                }

                candidateMatches.Add(trackedDownload?.RemoteContent?.AmbiguousGames);

                if (game == null)
                {
                    var localContent = new LocalContent();
                    localContent.Path = file;
                    localContent.ReleaseGroup = Parser.ReleaseGroupParser.ParseReleaseGroup(file);
                    localContent.Quality = QualityParser.ParseQuality(file);
                    localContent.Languages = LanguageParser.ParseLanguages(file);
                    localContent.Size = _diskProvider.GetFileSize(file);

                    var ambiguousGames = candidateMatches.FirstOrDefault(c => c.IsAmbiguous());

                    var rejection = ambiguousGames != null
                        ? new ImportRejection(ImportRejectionReason.MultipleGames, ambiguousGames.ToAmbiguousGamesMessage())
                        : new ImportRejection(ImportRejectionReason.UnknownGame, "Unknown Series");

                    return MapItem(new ImportDecision(localContent, rejection),
                        rootFolder,
                        downloadId,
                        null);
                }

                var downloadClientItemInfo = trackedDownload?.DownloadItem == null ? null : Parser.Parser.ParseTitle(trackedDownload.DownloadItem.Title);

                var importDecisions = _importDecisionMaker.GetImportDecisions(new List<string> { file },
                    game,
                    trackedDownload?.DownloadItem,
                    downloadClientItemInfo,
                    null,
                    SceneSource(game, baseFolder));

                if (importDecisions.Any())
                {
                    return MapItem(importDecisions.First(), rootFolder, downloadId, null);
                }
            }
            catch (Exception ex)
            {
                _logger.Warn(ex, "Failed to process file: {0}", file);
            }

            return new ManualImportItem
            {
                DownloadId = downloadId,
                Path = file,
                RelativePath = rootFolder.GetRelativePath(file),
                Name = Path.GetFileNameWithoutExtension(file),
                Size = _diskProvider.GetFileSize(file),
                Rejections = new List<ImportRejection>()
            };
        }

        private List<ManualImportItem> ProcessDownloadDirectory(string rootFolder, List<string> videoFiles)
        {
            var items = new List<ManualImportItem>();

            foreach (var file in videoFiles)
            {
                var localContent = new LocalContent();
                localContent.Path = file;
                localContent.Quality = new QualityModel(Quality.Unknown);
                localContent.Languages = new List<Language> { Language.Unknown };
                localContent.Size = _diskProvider.GetFileSize(file);

                items.Add(MapItem(new ImportDecision(localContent), rootFolder, null, null));
            }

            return items;
        }

        private bool SceneSource(Game game, string folder)
        {
            return !(game.Path.PathEquals(folder) || game.Path.IsParentPath(folder));
        }

        private TrackedDownload GetTrackedDownload(string downloadId)
        {
            if (downloadId.IsNotNullOrWhiteSpace())
            {
                var trackedDownload = _trackedDownloadService.Find(downloadId);

                return trackedDownload;
            }

            return null;
        }

        private ManualImportItem MapItem(ImportDecision decision, string rootFolder, string downloadId, string folderName)
        {
            var item = new ManualImportItem();

            item.Path = decision.LocalContent.Path;
            item.FolderName = folderName;
            item.RelativePath = rootFolder.GetRelativePath(decision.LocalContent.Path);
            item.Name = Path.GetFileNameWithoutExtension(decision.LocalContent.Path);
            item.DownloadId = downloadId;

            if (decision.LocalContent.Contents.Any() && decision.LocalContent.Contents.Select(c => c.PlatformId).Distinct().Count() == 1)
            {
                var platformIds = decision.LocalContent.Contents.Select(c => c.PlatformId).Distinct().ToList();

                if (platformIds.Empty())
                {
                    _logger.Warn("Expected one port, but found none for: {0}", decision.LocalContent.Path);
                }
                else if (platformIds.Count > 1)
                {
                    _logger.Warn("Expected one port, but found {0} ({1}) for: {2}", platformIds.Count, string.Join(", ", platformIds), decision.LocalContent.Path);
                }
                else
                {
                    item.PlatformId = decision.LocalContent.PlatformId;
                    item.Contents = decision.LocalContent.Contents;
                }
            }

            item.ReleaseGroup = decision.LocalContent.ReleaseGroup;
            item.Quality = decision.LocalContent.Quality;
            item.Languages = decision.LocalContent.Languages;
            item.Size = _diskProvider.GetFileSize(decision.LocalContent.Path);
            item.Rejections = decision.Rejections;
            item.IndexerFlags = (int)decision.LocalContent.IndexerFlags;
            item.ReleaseType = decision.LocalContent.ReleaseType;

            if (decision.LocalContent.Game != null)
            {
                item.Game = decision.LocalContent.Game;

                if (item.PlatformId.HasValue)
                {
                    item.CustomFormats = _localContentFormatCalculator.ParseContentCustomFormats(decision.LocalContent);
                    item.CustomFormatScore = item.Game.QualityProfile?.Value.CalculateCustomFormatScore(item.CustomFormats) ?? 0;
                }
            }

            return item;
        }

        private ManualImportItem MapItem(ContentFile contentFile, Game game, string folderName, List<Content> contents)
        {
            var item = new ManualImportItem();

            item.Path = Path.Combine(game.Path, contentFile.RelativePath);
            item.FolderName = folderName;
            item.RelativePath = contentFile.RelativePath;
            item.Name = Path.GetFileNameWithoutExtension(contentFile.Path);
            item.Game = game;
            item.PlatformId = contentFile.PlatformId;
            item.Contents = contents.Where(e => e.ContentFileId == contentFile.Id).ToList();
            item.ReleaseGroup = contentFile.ReleaseGroup;
            item.Quality = contentFile.Quality;
            item.Languages = contentFile.Languages;
            item.IndexerFlags = (int)contentFile.IndexerFlags;
            item.ReleaseType = contentFile.ReleaseType;
            item.Size = _diskProvider.GetFileSize(item.Path);
            item.Rejections = Enumerable.Empty<ImportRejection>();
            item.ContentFileId = contentFile.Id;
            item.CustomFormats = _formatCalculator.ParseCustomFormat(contentFile, game);

            return item;
        }

        public void Execute(ManualImportCommand message)
        {
            _logger.ProgressTrace("Manually importing {0} files using mode {1}", message.Files.Count, message.ImportMode);

            var imported = new List<ImportResult>();
            var importedTrackedDownload = new List<ManuallyImportedFile>();
            var importedUntrackedDownload = new List<ImportResult>();

            for (var i = 0; i < message.Files.Count; i++)
            {
                _logger.ProgressTrace("Processing file {0} of {1}", i + 1, message.Files.Count);

                var file = message.Files[i];
                var game = _gameService.GetGame(file.GameId);
                var contents = _contentService.GetContents(file.ContentIds);
                var fileContentInfo = Parser.Parser.ParsePath(file.Path) ?? new ParsedContentInfo();
                var existingFile = game.Path.IsParentPath(file.Path);

                TrackedDownload trackedDownload = null;

                var localContent = new LocalContent
                {
                    ExistingFile = existingFile,
                    Contents = contents,
                    FileContentInfo = fileContentInfo,
                    Path = file.Path,
                    ReleaseGroup = file.ReleaseGroup,
                    Quality = file.Quality,
                    Languages = file.Languages,
                    IndexerFlags = (IndexerFlags)file.IndexerFlags,
                    ReleaseType = file.ReleaseType,
                    Game = game,
                    Size = 0
                };

                if (file.DownloadId.IsNotNullOrWhiteSpace())
                {
                    trackedDownload = _trackedDownloadService.Find(file.DownloadId);
                    localContent.DownloadClientContentInfo = trackedDownload?.RemoteContent?.ParsedContentInfo;
                    localContent.DownloadItem = trackedDownload?.DownloadItem;
                }

                if (file.FolderName.IsNotNullOrWhiteSpace())
                {
                    localContent.FolderContentInfo = Parser.Parser.ParseTitle(file.FolderName);
                    localContent.SceneSource = !existingFile;
                }

                // Augment content file so imported files have all additional information an automatic import would
                localContent = _aggregationService.Augment(localContent, trackedDownload?.DownloadItem);

                // Apply the user-chosen values.
                localContent.Game = game;
                localContent.Contents = contents;
                localContent.ReleaseGroup = file.ReleaseGroup;
                localContent.Quality = file.Quality;
                localContent.IndexerFlags = (IndexerFlags)file.IndexerFlags;
                localContent.ReleaseType = file.ReleaseType;

                if (file.Languages is { Count: > 0 } && file.Languages.All(l => l is not null && l.IsValid()))
                {
                    localContent.Languages = file.Languages;
                }

                _localContentFormatCalculator.UpdateContentCustomFormats(localContent);

                // TODO: Cleanup non-tracked downloads

                var importDecision = new ImportDecision(localContent);

                if (trackedDownload == null)
                {
                    var importResult = _importApprovedContents.Import(new List<ImportDecision> { importDecision }, !existingFile, null, message.ImportMode);

                    imported.AddRange(importResult);
                    importedUntrackedDownload.AddRange(importResult);
                }
                else
                {
                    var importResult = _importApprovedContents.Import(new List<ImportDecision> { importDecision }, true, trackedDownload.DownloadItem, message.ImportMode).First();

                    imported.Add(importResult);

                    importedTrackedDownload.Add(new ManuallyImportedFile
                    {
                        TrackedDownload = trackedDownload,
                        ImportResult = importResult
                    });
                }
            }

            if (imported.Any())
            {
                _logger.ProgressTrace("Manually imported {0} files", imported.Count);
            }

            var untrackedImports = importedUntrackedDownload.Where(i => i.Result == ImportResultType.Imported).ToList();

            if (untrackedImports.Any())
            {
                foreach (var groupedUntrackedImport in untrackedImports.GroupBy(i => new { i.ContentFile.GameId, i.ContentFile.PlatformId }))
                {
                    var localContents = groupedUntrackedImport.Select(u => u.ImportDecision.LocalContent).ToList();
                    var contentFiles = groupedUntrackedImport.Select(u => u.ContentFile).ToList();
                    var localContent = localContents.First();
                    var game = localContent.Game;
                    var sourcePath = localContents.Select(l => l.Path).ToList().GetLongestCommonPath();
                    var contents = localContents.SelectMany(l => l.Contents).ToList();
                    var parsedContentInfo = localContent.FolderContentInfo ?? localContent.FileContentInfo;

                    _eventAggregator.PublishEvent(new UntrackedDownloadCompletedEvent(game, contents, contentFiles, parsedContentInfo, sourcePath));
                }
            }

            foreach (var groupedTrackedDownload in importedTrackedDownload.GroupBy(i => i.TrackedDownload.DownloadItem.DownloadId).ToList())
            {
                var trackedDownload = groupedTrackedDownload.First().TrackedDownload;
                var importedGame = groupedTrackedDownload.First().ImportResult.ImportDecision.LocalContent.Game;
                var outputPath = trackedDownload.ImportItem.OutputPath.FullPath;

                if (_diskProvider.FolderExists(outputPath))
                {
                    if (_downloadedContentsImportService.ShouldDeleteFolder(
                            new DirectoryInfo(outputPath), importedGame) &&
                        trackedDownload.DownloadItem.CanMoveFiles)
                    {
                        _diskProvider.DeleteFolder(outputPath, true);
                    }
                }

                var importedResults = groupedTrackedDownload.Select(c => c.ImportResult)
                    .Where(c => c.Result == ImportResultType.Imported)
                    .ToList();

                var allContentsImported = importedResults
                                                                .SelectMany(c => c.ImportDecision.LocalContent.Contents).Count() >=
                                                                    Math.Max(1, trackedDownload.RemoteContent?.Contents?.Count ?? 1);

                if (allContentsImported)
                {
                    var contentFiles = importedResults.Select(i => i.ContentFile).ToList();
                    var importedContents = importedResults.SelectMany(i => i.ImportDecision.LocalContent.Contents).ToList();

                    trackedDownload.State = TrackedDownloadState.Imported;
                    _eventAggregator.PublishEvent(new DownloadCompletedEvent(trackedDownload, importedGame, importedContents, contentFiles, importedResults.First().ImportDecision.LocalContent.Release));
                }
            }
        }
    }
}
