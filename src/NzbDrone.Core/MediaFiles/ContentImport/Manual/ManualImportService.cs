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
using NzbDrone.Core.Platforms;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.MediaFiles.ContentImport.Manual
{
    public interface IManualImportService
    {
        List<ManualImportItem> GetMediaFiles(int gameId, int? platformId);
        List<ManualImportItem> GetMediaFiles(string path, string downloadId, int? gameId, bool filterExistingFiles);
        ManualImportItem ReprocessItem(string path, string downloadId, int gameId, int? platformId, List<int> contentIds, string releaseGroup, List<Language> languages, int indexerFlags);
    }

    public class ManualImportService : IExecute<ManualImportCommand>, IManualImportService
    {
        private readonly IDiskProvider _diskProvider;
        private readonly IParsingService _parsingService;
        private readonly ILibraryElementService _libraryElementService;
        private readonly IDiskElementService _diskElementService;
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
        private readonly IPlatformService _platformService;
        private readonly IEventAggregator _eventAggregator;
        private readonly IPlatformPathService _platformPathService;
        private readonly Logger _logger;

        public ManualImportService(IDiskProvider diskProvider,
                                   IParsingService parsingService,
                                   ILibraryElementService libraryElementService,
                                   IDiskElementService diskElementService,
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
                                   IPlatformService platformService,
                                   IEventAggregator eventAggregator,
                                   IPlatformPathService platformPathService,
                                   Logger logger)
        {
            _diskProvider = diskProvider;
            _parsingService = parsingService;
            _libraryElementService = libraryElementService;
            _diskElementService = diskElementService;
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
            _platformService = platformService;
            _eventAggregator = eventAggregator;
            _platformPathService = platformPathService;
            _logger = logger;
        }

        public List<ManualImportItem> GetMediaFiles(int gameId, int? platformId)
        {
            var game = _gameService.GetGame(gameId);
            var gameFiles = platformId.HasValue ? _mediaFileService.GetFilesByPort(gameId, platformId.Value) : _mediaFileService.GetFilesByGame(gameId);
            var contents = _contentService.GetContentByGame(game.Id);
            var items = gameFiles.Select(contentFile => MapItem(contentFile, game, contents)).ToList();

            if (platformId.HasValue)
            {
                return items;
            }

            foreach (var folder in GetUsableFolders(contents.Select(c => c.PlatformId).Distinct().ToList()))
            {
                items.AddRange(_libraryElementService.FindUnlinked(folder).Select(element =>
                {
                    var rejection = _diskElementService.FindInLibrary(element.Path, folder.PlatformKey).Rejection;

                    return new ManualImportItem
                    {
                        Path = element.Path,
                        RelativePath = folder.Path.GetRelativePath(element.Path),
                        Name = GetName(element.Path, element.IsFolder),
                        Game = game,
                        PlatformId = folder.PlatformId,
                        Contents = new List<Content>(),
                        ReleaseGroup = null,
                        Languages = new List<Language> { Language.Unknown },
                        Size = _diskProvider.GetElementSize(element.Path),
                        Rejections = rejection == null ? [] : [rejection]
                    };
                }));
            }

            return items;
        }

        // An element of a folder that may be on an unplugged disk is not offered
        private IEnumerable<PlatformFolder> GetUsableFolders(List<int> platformIds)
        {
            return _platformService.GetFolders()
                .Where(folder => platformIds.Contains(folder.PlatformId) && _platformPathService.GetState(folder.PlatformId) == PlatformFolderState.Usable);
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

            path = Path.TrimEndingDirectorySeparator(path);

            if (!_diskProvider.FolderExists(path))
            {
                if (!_diskProvider.FileExists(path))
                {
                    return new List<ManualImportItem>();
                }

                var rootFolder = Path.GetDirectoryName(path);
                return new List<ManualImportItem> { ProcessElement(rootFolder, path, downloadId) };
            }

            return ProcessFolder(path, downloadId, gameId, filterExistingFiles);
        }

        public ManualImportItem ReprocessItem(string path, string downloadId, int gameId, int? platformId, List<int> contentIds, string releaseGroup, List<Language> languages, int indexerFlags)
        {
            var rootFolder = Path.GetDirectoryName(path);
            var isFolder = _diskProvider.FolderExists(path);
            var game = _gameService.GetGame(gameId);

            var languageParse = LanguageParser.ParseLanguages(path);

            if (languageParse.Count <= 1 && languageParse.First() == Language.Unknown && game != null)
            {
                languageParse = new List<Language> { Language.English };
                _logger.Debug("Language couldn't be parsed from release, falling back to English");
            }

            if (contentIds.Any())
            {
                var downloadClientItem = GetTrackedDownload(downloadId)?.DownloadItem;
                var contents = _contentService.GetContents(contentIds);
                var finalReleaseGroup = releaseGroup ?? Parser.Parser.ParsePath(path, isFolder)?.ReleaseGroup;
                var finalLanguages =
                    languages?.Count <= 1 && (languages?.SingleOrDefault() ?? Language.Unknown) == Language.Unknown
                        ? languageParse
                        : languages;

                var localContent = new LocalContent();
                localContent.Game = game;
                localContent.Contents = contents;
                localContent.IsFolder = isFolder;
                localContent.FileContentInfo = Parser.Parser.ParsePath(path, isFolder);
                localContent.DownloadClientContentInfo = downloadClientItem == null ? null : GameReleaseParser.Parse(downloadClientItem.Title);
                localContent.DownloadItem = downloadClientItem;
                localContent.Path = path;
                localContent.SceneSource = !IsInLibrary(path);
                localContent.ExistingFile = IsInLibrary(path);
                localContent.Size = _diskProvider.GetElementSize(path);
                localContent.ReleaseGroup = finalReleaseGroup;
                localContent.Languages = finalLanguages;
                localContent.IndexerFlags = (IndexerFlags)indexerFlags;

                _localContentFormatCalculator.UpdateContentCustomFormats(localContent);

                // Augment content file so imported files have all additional information an automatic import would
                localContent = _aggregationService.Augment(localContent, downloadClientItem);

                // Reapply the user-chosen values.
                localContent.Game = game;
                localContent.Contents = contents;
                localContent.ReleaseGroup = finalReleaseGroup;
                localContent.Languages = finalLanguages;
                localContent.IndexerFlags = (IndexerFlags)indexerFlags;

                var decision = _importDecisionMaker.GetDecision(localContent, downloadClientItem);
                var item = MapItem(decision, rootFolder, downloadId, null);

                // The path identifies the item: the file to take in the folder is read again by the import
                item.Path = path;
                item.RelativePath = rootFolder.GetRelativePath(path);
                item.Name = GetName(path, isFolder);

                return item;
            }

            // This case will happen if the user selected a port, but didn't select the contents in the port then changed the language.
            // Instead of overriding their port selection let it persist and reject it with an appropriate error.

            if (platformId.HasValue)
            {
                var downloadClientItem = GetTrackedDownload(downloadId)?.DownloadItem;
                var fileContentInfo = Parser.Parser.ParsePath(path, isFolder);

                var localContent = new LocalContent
                {
                    Game = game,
                    Contents = new List<Content>(),
                    IsFolder = isFolder,
                    FileContentInfo = fileContentInfo,
                    DownloadClientContentInfo = downloadClientItem == null
                        ? null
                        : GameReleaseParser.Parse(downloadClientItem.Title),
                    DownloadItem = downloadClientItem,
                    Path = path,
                    SceneSource = !IsInLibrary(path),
                    ExistingFile = IsInLibrary(path),
                    Size = _diskProvider.GetElementSize(path),
                    ReleaseGroup = releaseGroup ?? fileContentInfo?.ReleaseGroup,
                    Criteria = GetCriteria(fileContentInfo),
                    Languages = languages?.Count <= 1 && (languages?.SingleOrDefault() ?? Language.Unknown) == Language.Unknown ? LanguageParser.ParseLanguages(path) : languages,
                    IndexerFlags = (IndexerFlags)indexerFlags
                };

                return MapItem(new ImportDecision(localContent, new ImportRejection(ImportRejectionReason.NoContents, "Contents not selected")), rootFolder, downloadId, null);
            }

            return ProcessElement(rootFolder, path, downloadId, game);
        }

        private List<ManualImportItem> ProcessFolder(string folder, string downloadId, int? gameId, bool filterExistingFiles)
        {
            var platformFolder = _platformService.GetFolders().FirstOrDefault(f => f.Path.PathEquals(folder));

            if (platformFolder != null)
            {
                return ProcessPlatformFolder(platformFolder, filterExistingFiles);
            }

            var trackedDownload = GetTrackedDownload(downloadId);
            var folderName = new DirectoryInfo(folder).Name;
            var game = gameId.HasValue
                ? _gameService.GetGame(gameId.Value)
                : _parsingService.GetGame(folderName) ?? trackedDownload?.RemoteContent?.Game;

            // A download is one game, and so is a folder of the library. Any other folder is one game too when its
            // name gives the game.
            if (game != null || trackedDownload != null || IsInLibrary(folder))
            {
                return new List<ManualImportItem> { ProcessElement(folder.GetParentPath(), folder, downloadId, game) };
            }

            return ProcessCandidates(folder, _diskElementService.GetCandidates(folder), downloadId);
        }

        private List<ManualImportItem> ProcessPlatformFolder(PlatformFolder folder, bool filterExistingFiles)
        {
            var candidates = filterExistingFiles
                ? _libraryElementService.FindUnlinked(folder).Select(element => element.Path).ToList()
                : _diskElementService.GetCandidateFolders(folder.Path).Concat(_diskElementService.GetCandidateFiles(folder.Path, folder.PlatformKey)).ToList();

            return ProcessCandidates(folder.Path, candidates, null);
        }

        private List<ManualImportItem> ProcessCandidates(string folder, List<string> candidates, string downloadId)
        {
            if (candidates.Count > 100)
            {
                _logger.Warn("Unable to determine game from folder name and found more than 100 files and folders. Skipping parsing");
                return ProcessDownloadDirectory(folder, candidates);
            }

            return candidates.Select(path => ProcessElement(folder, path, downloadId)).ToList();
        }

        private ManualImportItem ProcessElement(string rootFolder, string path, string downloadId, Game game = null)
        {
            var isFolder = _diskProvider.FolderExists(path);
            var folderName = isFolder ? Path.GetFileName(path) : null;

            try
            {
                var trackedDownload = GetTrackedDownload(downloadId);
                var relativePath = rootFolder.GetRelativePath(path);
                var fileContentInfo = Parser.Parser.ParsePath(path, isFolder);

                var candidateMatches = new List<List<Game>>();

                if (game == null)
                {
                    var nameMatch = _parsingService.GetGameMatch(relativePath);
                    game = nameMatch.Game;
                    candidateMatches.Add(nameMatch.AmbiguousGames);
                }

                if (trackedDownload != null && game == null)
                {
                    game = trackedDownload?.RemoteContent?.Game;
                }

                if (game == null && fileContentInfo != null)
                {
                    var titleMatches = _gameService.FindAllByTitle(fileContentInfo.GameTitle);

                    if (titleMatches.Count == 1)
                    {
                        game = titleMatches.First();
                    }

                    candidateMatches.Add(titleMatches);
                }

                candidateMatches.Add(trackedDownload?.RemoteContent?.AmbiguousGames);

                if (game == null)
                {
                    var element = _diskElementService.Find(path, trackedDownload?.RemoteContent?.Platform?.Key ?? fileContentInfo?.PlatformKey);
                    var localContent = new LocalContent();
                    localContent.Path = path;
                    localContent.IsFolder = isFolder;
                    localContent.ReleaseGroup = fileContentInfo?.ReleaseGroup;
                    localContent.Criteria = GetCriteria(fileContentInfo);
                    localContent.Languages = LanguageParser.ParseLanguages(path);

                    var ambiguousGames = candidateMatches.FirstOrDefault(c => c.IsAmbiguous());

                    var rejections = new List<ImportRejection>
                    {
                        ambiguousGames != null
                            ? new ImportRejection(ImportRejectionReason.MultipleGames, ambiguousGames.ToAmbiguousGamesMessage())
                            : new ImportRejection(ImportRejectionReason.UnknownGame, "Unknown Game")
                    };

                    rejections.AddIfNotNull(element.Rejection);

                    return MapItem(new ImportDecision(localContent, rejections.ToArray()), rootFolder, downloadId, null);
                }

                var downloadClientItemInfo = trackedDownload?.DownloadItem == null ? null : GameReleaseParser.Parse(trackedDownload.DownloadItem.Title);

                var importDecisions = _importDecisionMaker.GetImportDecisions(new List<string> { path },
                    game,
                    trackedDownload?.DownloadItem,
                    downloadClientItemInfo,
                    isFolder ? GameReleaseParser.Parse(folderName) : null,
                    !IsInLibrary(path));

                if (importDecisions.Any())
                {
                    return MapItem(importDecisions.First(), rootFolder, downloadId, folderName);
                }
            }
            catch (Exception ex)
            {
                _logger.Warn(ex, "Failed to process: {0}", path);
            }

            return new ManualImportItem
            {
                DownloadId = downloadId,
                Path = path,
                RelativePath = rootFolder.GetRelativePath(path),
                Name = GetName(path, isFolder),
                Size = _diskProvider.GetElementSize(path),
                Rejections = new List<ImportRejection>()
            };
        }

        private List<ManualImportItem> ProcessDownloadDirectory(string rootFolder, List<string> paths)
        {
            var items = new List<ManualImportItem>();

            foreach (var path in paths)
            {
                var localContent = new LocalContent();
                localContent.Path = path;
                localContent.IsFolder = _diskProvider.FolderExists(path);
                localContent.Languages = new List<Language> { Language.Unknown };

                items.Add(MapItem(new ImportDecision(localContent), rootFolder, null, null));
            }

            return items;
        }

        // A name that gives no criterion is not taken for the name of a release, as in AggregateCriteria
        private static ReleaseCriteria GetCriteria(ParsedContentInfo contentInfo)
        {
            return contentInfo?.Criteria is { IsEmpty: false } criteria ? criteria : null;
        }

        private static string GetName(string path, bool isFolder)
        {
            return isFolder ? Path.GetFileName(path) : Path.GetFileNameWithoutExtension(path);
        }

        private bool IsInLibrary(string path)
        {
            return _platformPathService.FindByElementPath(path) != null;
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
            item.Name = GetName(decision.LocalContent.Path, decision.LocalContent.IsFolder);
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
            item.Languages = decision.LocalContent.Languages;
            item.Criteria = decision.LocalContent.Criteria;
            item.Size = _diskProvider.GetElementSize(decision.LocalContent.Path);
            item.Rejections = decision.Rejections;
            item.IndexerFlags = (int)decision.LocalContent.IndexerFlags;

            if (decision.LocalContent.Game != null)
            {
                item.Game = decision.LocalContent.Game;

                if (item.PlatformId.HasValue)
                {
                    item.CustomFormats = _localContentFormatCalculator.ParseContentCustomFormats(decision.LocalContent);
                    item.CustomFormatScore = _platformService.GetById(item.PlatformId.Value).PreferenceProfile.CalculateCustomFormatScore(item.CustomFormats);
                }
            }

            return item;
        }

        private ManualImportItem MapItem(ContentFile contentFile, Game game, List<Content> contents)
        {
            var item = new ManualImportItem();

            item.Path = _platformPathService.TryGetPath(contentFile, out var path) ? path : contentFile.RelativePath;
            item.RelativePath = contentFile.RelativePath;
            item.Name = GetName(contentFile.RelativePath, contentFile.IsFolder);
            item.Game = game;
            item.PlatformId = contentFile.PlatformId;
            item.Contents = contents.Where(e => e.ContentFileId == contentFile.Id).ToList();
            item.ReleaseGroup = contentFile.ReleaseGroup;
            item.Languages = contentFile.Languages;
            item.Criteria = contentFile.Criteria;
            item.IndexerFlags = (int)contentFile.IndexerFlags;
            item.Size = path != null && _diskProvider.ElementExists(path) ? _diskProvider.GetElementSize(path) : contentFile.Size;
            item.Rejections = Enumerable.Empty<ImportRejection>();
            item.ContentFileId = contentFile.Id;
            item.CustomFormats = _formatCalculator.ParseCustomFormat(contentFile, game);
            item.CustomFormatScore = _platformService.GetById(contentFile.PlatformId).PreferenceProfile.CalculateCustomFormatScore(item.CustomFormats);

            return item;
        }

        // The user can overrule the import rules, not what a game is on disk (ADR 0007)
        private ImportRejection FindElement(string path, List<Content> contents, bool isInLibrary, out DiskElement element)
        {
            element = null;

            if (contents.Count != 1)
            {
                return contents.Empty()
                    ? new ImportRejection(ImportRejectionReason.NoContents, "Contents not selected")
                    : new ImportRejection(ImportRejectionReason.MultipleContents, "A file or a folder can only hold one content");
            }

            var platformKey = _platformService.GetById(contents.Single().PlatformId).Key;

            element = isInLibrary ? _diskElementService.FindInLibrary(path, platformKey) : _diskElementService.Find(path, platformKey);

            if (element.Rejection != null || !isInLibrary)
            {
                return element.Rejection;
            }

            var refusal = _libraryElementService.FindLinkRefusal(path, contents);

            return refusal == null ? null : new ImportRejection(ImportRejectionReason.NotLinkable, refusal);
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

                // What is in the library is linked where it is, even when it comes from a download: moving it could
                // take the element of another game
                var existingFile = IsInLibrary(file.Path);
                var rejection = FindElement(file.Path, contents, existingFile, out var element);

                if (rejection != null)
                {
                    _logger.Warn("Unable to import {0}: {1}", file.Path, rejection.Message);

                    var rejectedContent = new LocalContent { Path = file.Path, Game = game, Contents = contents };
                    imported.Add(new ImportResult(new ImportDecision(rejectedContent, rejection), rejection.Message));

                    continue;
                }

                var fileContentInfo = Parser.Parser.ParsePath(element.Path, element.IsFolder) ?? new ParsedContentInfo();

                TrackedDownload trackedDownload = null;

                var localContent = new LocalContent
                {
                    ExistingFile = existingFile,
                    SceneSource = !existingFile,
                    Contents = contents,
                    FileContentInfo = fileContentInfo,
                    Path = element.Path,
                    IsFolder = element.IsFolder,
                    ReleaseGroup = file.ReleaseGroup,
                    Languages = file.Languages,
                    IndexerFlags = (IndexerFlags)file.IndexerFlags,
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
                    localContent.FolderContentInfo = GameReleaseParser.Parse(file.FolderName);
                }

                // Augment content file so imported files have all additional information an automatic import would
                localContent = _aggregationService.Augment(localContent, trackedDownload?.DownloadItem);

                // Apply the user-chosen values.
                localContent.Game = game;
                localContent.Contents = contents;
                localContent.ReleaseGroup = file.ReleaseGroup;
                localContent.IndexerFlags = (IndexerFlags)file.IndexerFlags;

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
                    var importResult = _importApprovedContents.Import(new List<ImportDecision> { importDecision }, !existingFile, trackedDownload.DownloadItem, message.ImportMode).First();

                    imported.Add(importResult);

                    importedTrackedDownload.Add(new ManuallyImportedFile
                    {
                        TrackedDownload = trackedDownload,
                        ImportResult = importResult
                    });
                }
            }

            if (imported.Any(i => i.Result == ImportResultType.Imported))
            {
                _logger.ProgressTrace("Manually imported {0} files", imported.Count(i => i.Result == ImportResultType.Imported));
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

                    // The folder that elements of the library have in common holds other games
                    var paths = localContents.Select(l => l.Path).ToList();
                    var sourcePath = paths.Count > 1 && !IsInLibrary(paths.First()) ? paths.GetLongestCommonPath() : paths.First();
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
                    if (_downloadedContentsImportService.ShouldDeleteFolder(new DirectoryInfo(outputPath)) &&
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
