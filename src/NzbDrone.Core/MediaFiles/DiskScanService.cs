using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using NLog;
using NzbDrone.Common;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Instrumentation.Extensions;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.MediaFiles.Commands;
using NzbDrone.Core.MediaFiles.ContentImport;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Platforms;
using NzbDrone.Core.RootFolders;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.MediaFiles
{
    public interface IDiskScanService
    {
        void Scan(Game game);
        List<DiskElement> FindUnlinkedElements(Game game, List<ContentFile> gameFiles);
    }

    public class DiskScanService :
        IDiskScanService,
        IExecute<RescanGameCommand>
    {
        private readonly IDiskProvider _diskProvider;
        private readonly IMakeImportDecision _importDecisionMaker;
        private readonly IImportApprovedContents _importApprovedContents;
        private readonly IConfigService _configService;
        private readonly IGameService _gameService;
        private readonly IMediaFileService _mediaFileService;
        private readonly IMediaFileTableCleanupService _mediaFileTableCleanupService;
        private readonly IRootFolderService _rootFolderService;
        private readonly IDiskElementService _diskElementService;
        private readonly IAbandonedElementService _abandonedElementService;
        private readonly IContentService _contentService;
        private readonly IPlatformService _platformService;
        private readonly IBuildFileNames _buildFileNames;
        private readonly IEventAggregator _eventAggregator;
        private readonly IPlatformPathService _platformPathService;
        private readonly Logger _logger;

        public DiskScanService(IDiskProvider diskProvider,
                               IMakeImportDecision importDecisionMaker,
                               IImportApprovedContents importApprovedContents,
                               IConfigService configService,
                               IGameService gameService,
                               IMediaFileService mediaFileService,
                               IMediaFileTableCleanupService mediaFileTableCleanupService,
                               IRootFolderService rootFolderService,
                               IDiskElementService diskElementService,
                               IAbandonedElementService abandonedElementService,
                               IContentService contentService,
                               IPlatformService platformService,
                               IBuildFileNames buildFileNames,
                               IEventAggregator eventAggregator,
                               IPlatformPathService platformPathService,
                               Logger logger)
        {
            _diskProvider = diskProvider;
            _importDecisionMaker = importDecisionMaker;
            _importApprovedContents = importApprovedContents;
            _configService = configService;
            _gameService = gameService;
            _mediaFileService = mediaFileService;
            _mediaFileTableCleanupService = mediaFileTableCleanupService;
            _rootFolderService = rootFolderService;
            _diskElementService = diskElementService;
            _abandonedElementService = abandonedElementService;
            _contentService = contentService;
            _platformService = platformService;
            _buildFileNames = buildFileNames;
            _eventAggregator = eventAggregator;
            _platformPathService = platformPathService;
            _logger = logger;
        }

        public void Scan(Game game)
        {
            var rootFolder = _rootFolderService.GetBestRootFolderPath(game.Path);

            var gameFolderExists = _diskProvider.FolderExists(game.Path);

            if (!gameFolderExists)
            {
                if (!_diskProvider.FolderExists(rootFolder))
                {
                    _logger.Warn("Game's root folder ({0}) doesn't exist.", rootFolder);
                    _eventAggregator.PublishEvent(new GameScanSkippedEvent(game, GameScanSkippedReason.RootFolderDoesNotExist));
                    return;
                }

                if (_diskProvider.FolderEmpty(rootFolder))
                {
                    _logger.Warn("Game's root folder ({0}) is empty.", rootFolder);
                    _eventAggregator.PublishEvent(new GameScanSkippedEvent(game, GameScanSkippedReason.RootFolderIsEmpty));
                    return;
                }
            }

            _logger.ProgressInfo("Scanning {0}", game.Title);

            if (!gameFolderExists)
            {
                if (_configService.CreateEmptyGameFolders)
                {
                    if (_configService.DeleteEmptyFolders)
                    {
                        _logger.Debug("Not creating missing game folder: {0} because delete empty game folders is enabled", game.Path);
                    }
                    else
                    {
                        _logger.Debug("Creating missing game folder: {0}", game.Path);

                        _diskProvider.CreateFolder(game.Path);
                        SetPermissions(game.Path);
                    }
                }
                else
                {
                    _logger.Debug("Game folder doesn't exist: {0}", game.Path);
                }

                CleanMediaFiles(game);
                CompletedScanning(game);

                return;
            }

            // First, or the record of a game that can be put back would be deleted
            _abandonedElementService.Recover(game);

            CleanMediaFiles(game);

            var gameFiles = _mediaFileService.GetFilesByGame(game.Id);

            var elementsStopwatch = Stopwatch.StartNew();
            var elements = FindUnlinkedElements(game, gameFiles);
            elementsStopwatch.Stop();
            _logger.Trace("Finished finding unlinked files and folders for: {0} [{1}]", game, elementsStopwatch.Elapsed);

            var decisionsStopwatch = Stopwatch.StartNew();
            var decisions = _importDecisionMaker.GetImportDecisions(elements.Where(e => e.Rejection == null).Select(e => e.Path).ToList(), game, false);
            decisionsStopwatch.Stop();
            _logger.Trace("Import decisions complete for: {0} [{1}]", game, decisionsStopwatch.Elapsed);
            _importApprovedContents.Import(decisions, false);

            // Update existing files that have a different file size

            var fileInfoStopwatch = Stopwatch.StartNew();
            var filesToUpdate = new List<ContentFile>();

            foreach (var file in gameFiles)
            {
                var path = _platformPathService.GetPath(game, file);
                var fileSize = _diskProvider.GetElementSize(path);

                if (file.Size == fileSize)
                {
                    continue;
                }

                file.Size = fileSize;
                filesToUpdate.Add(file);
            }

            if (filesToUpdate.Any())
            {
                _mediaFileService.Update(filesToUpdate);
            }

            fileInfoStopwatch.Stop();
            _logger.Trace("Reprocessing existing files complete for: {0} [{1}]", game, decisionsStopwatch.Elapsed);

            RemoveEmptyGameFolder(game);

            CompletedScanning(game);
        }

        private void CleanMediaFiles(Game game)
        {
            _logger.Debug("{0} Cleaning up media files in DB", game);
            _mediaFileTableCleanupService.Clean(game);
        }

        private void CompletedScanning(Game game)
        {
            _logger.Info("Completed scanning disk for {0}", game.Title);
            _eventAggregator.PublishEvent(new GameScannedEvent(game));
        }

        // A linked folder is one game: nothing in it is another one
        public List<DiskElement> FindUnlinkedElements(Game game, List<ContentFile> gameFiles)
        {
            var linkedPaths = gameFiles.Select(f => _platformPathService.GetPath(game, f)).ToList();
            var portPlatformKeys = new Dictionary<string, string>(PathEqualityComparer.Instance);

            foreach (var platformId in _contentService.GetContentByGame(game.Id).Select(c => c.PlatformId).Distinct())
            {
                portPlatformKeys[_buildFileNames.BuildPortPath(game, platformId)] = _platformService.GetById(platformId).Key;
            }

            return FindUnlinkedElements(game.Path, null, linkedPaths, portPlatformKeys);
        }

        private List<DiskElement> FindUnlinkedElements(string folder, string platformKey, List<string> linkedPaths, Dictionary<string, string> portPlatformKeys)
        {
            var elements = new List<DiskElement>();

            foreach (var path in _diskElementService.GetCandidates(folder))
            {
                if (linkedPaths.Any(linkedPath => linkedPath.PathEquals(path)))
                {
                    continue;
                }

                var isPortFolder = portPlatformKeys.TryGetValue(path, out var portPlatformKey);

                if (isPortFolder || linkedPaths.Any(path.IsParentPath))
                {
                    elements.AddRange(FindUnlinkedElements(path, portPlatformKey ?? platformKey, linkedPaths, portPlatformKeys));
                }
                else
                {
                    elements.Add(_diskElementService.FindByName(path, platformKey));
                }
            }

            return elements;
        }

        private void SetPermissions(string path)
        {
            if (!_configService.SetPermissionsLinux)
            {
                return;
            }

            try
            {
                _diskProvider.SetPermissions(path, _configService.ChmodFolder, _configService.ChownGroup);
            }
            catch (Exception ex)
            {
                _logger.Warn(ex, "Unable to apply permissions to: " + path);
                _logger.Debug(ex, ex.Message);
            }
        }

        private void RemoveEmptyGameFolder(Game game)
        {
            var path = game.Path;

            if (_configService.DeleteEmptyFolders)
            {
                _diskProvider.RemoveEmptyFolders(path, _mediaFileService.GetFolderPaths(game));

                if (_diskProvider.FolderEmpty(path))
                {
                    _diskProvider.DeleteFolder(path, false);
                }
            }
        }

        public void Execute(RescanGameCommand message)
        {
            if (message.GameId.HasValue)
            {
                var game = _gameService.GetGame(message.GameId.Value);
                Scan(game);
            }
            else
            {
                var allGames = _gameService.GetAllGames();

                foreach (var game in allGames)
                {
                    Scan(game);
                }
            }
        }
    }
}
