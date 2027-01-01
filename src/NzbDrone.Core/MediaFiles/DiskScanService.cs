using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Instrumentation.Extensions;
using NzbDrone.Core.MediaFiles.Commands;
using NzbDrone.Core.MediaFiles.ContentImport;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Platforms;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.MediaFiles
{
    public interface IDiskScanService
    {
        void Scan(List<Game> games);
    }

    // Reads the folders of the Platforms, each of them once whatever the number of Games. Nothing on disk is
    // moved, renamed or deleted, except what an interruption left in the temporary folders.
    public class DiskScanService :
        IDiskScanService,
        IExecute<RescanGameCommand>
    {
        private readonly IDiskProvider _diskProvider;
        private readonly IMakeImportDecision _importDecisionMaker;
        private readonly IImportApprovedContents _importApprovedContents;
        private readonly IGameService _gameService;
        private readonly IMediaFileService _mediaFileService;
        private readonly IMediaFileTableCleanupService _mediaFileTableCleanupService;
        private readonly ILibraryElementService _libraryElementService;
        private readonly IUserUnlinkedElementService _userUnlinkedElementService;
        private readonly IAbandonedElementService _abandonedElementService;
        private readonly IContentService _contentService;
        private readonly IParsingService _parsingService;
        private readonly IPlatformService _platformService;
        private readonly IPlatformPathService _platformPathService;
        private readonly IEventAggregator _eventAggregator;
        private readonly Logger _logger;

        public DiskScanService(IDiskProvider diskProvider,
                               IMakeImportDecision importDecisionMaker,
                               IImportApprovedContents importApprovedContents,
                               IGameService gameService,
                               IMediaFileService mediaFileService,
                               IMediaFileTableCleanupService mediaFileTableCleanupService,
                               ILibraryElementService libraryElementService,
                               IUserUnlinkedElementService userUnlinkedElementService,
                               IAbandonedElementService abandonedElementService,
                               IContentService contentService,
                               IParsingService parsingService,
                               IPlatformService platformService,
                               IPlatformPathService platformPathService,
                               IEventAggregator eventAggregator,
                               Logger logger)
        {
            _diskProvider = diskProvider;
            _importDecisionMaker = importDecisionMaker;
            _importApprovedContents = importApprovedContents;
            _gameService = gameService;
            _mediaFileService = mediaFileService;
            _mediaFileTableCleanupService = mediaFileTableCleanupService;
            _libraryElementService = libraryElementService;
            _userUnlinkedElementService = userUnlinkedElementService;
            _abandonedElementService = abandonedElementService;
            _contentService = contentService;
            _parsingService = parsingService;
            _platformService = platformService;
            _platformPathService = platformPathService;
            _eventAggregator = eventAggregator;
            _logger = logger;
        }

        public void Scan(List<Game> games)
        {
            if (games.Empty())
            {
                return;
            }

            var gameIds = games.Select(g => g.Id).ToList();
            var platformIds = _contentService.GetContentsByGames(gameIds)
                .Select(c => (c.GameId, c.PlatformId))
                .Concat(_mediaFileService.GetFilesByGameIds(gameIds).Select(f => (f.GameId, f.PlatformId)))
                .ToLookup(p => p.GameId, p => p.PlatformId);
            var folders = FindUsableFolders(platformIds.SelectMany(p => p).Distinct().ToList());

            // A Game without any Port has nothing to scan, and is not skipped
            var skippedGames = games.Where(g => platformIds.Contains(g.Id) && !platformIds[g.Id].Any(id => folders.Any(f => f.PlatformId == id))).ToList();
            var scannedGames = games.Except(skippedGames).ToList();

            foreach (var folder in folders)
            {
                // First, or the record of a game that can be put back would be deleted
                Try(() => _abandonedElementService.Recover(folder), folder);
            }

            foreach (var game in scannedGames)
            {
                _logger.ProgressInfo("Scanning {0}", game.Title);
                _mediaFileTableCleanupService.Clean(game);
            }

            foreach (var folder in folders)
            {
                Try(() => _userUnlinkedElementService.Clean(folder), folder);
                Try(() => LinkElements(folder, scannedGames), folder);
                Try(() => UpdateSizes(folder, gameIds), folder);
            }

            foreach (var game in skippedGames)
            {
                _logger.Warn("{0} was not scanned: the folder of none of its platforms can be used", game.Title);
                _eventAggregator.PublishEvent(new GameScanSkippedEvent(game, GameScanSkippedReason.PlatformFolderUnusable));
            }

            foreach (var game in scannedGames)
            {
                _logger.Info("Completed scanning disk for {0}", game.Title);
                _eventAggregator.PublishEvent(new GameScannedEvent(game));
            }
        }

        private List<PlatformFolder> FindUsableFolders(List<int> platformIds)
        {
            var folders = new List<PlatformFolder>();

            foreach (var folder in _platformService.GetFolders().Where(f => platformIds.Contains(f.PlatformId)))
            {
                var reason = _platformPathService.FindUnusableReason(folder.PlatformId);

                if (reason == null)
                {
                    folders.Add(folder);
                }
                else
                {
                    _logger.Warn("{0}. Skipping its scan", reason);
                }
            }

            return folders;
        }

        // Another folder is still scanned when one cannot be read
        private void Try(Action action, PlatformFolder folder)
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Unable to scan the folder of {0}: {1}", folder.PlatformName, folder.Path);
            }
        }

        // Only an element whose name designates one Content without a file, and that the user did not take from a Game.
        // The others are left to the user.
        private void LinkElements(PlatformFolder folder, List<Game> games)
        {
            var gameIds = games.Select(g => g.Id).ToHashSet();
            var years = games.Where(g => g.Year > 0).Select(g => g.Year.ToString()).ToHashSet();
            var elements = _libraryElementService.FindUnlinked(folder)
                .Select(element => (element.Path, Name: ElementName.GetTitle(Path.GetFileName(element.Path), element.IsFolder)))
                .Where(element => years.Any(element.Name.Contains))
                .Select(element => (element.Path, Content: _parsingService.FindLibraryContent(element.Name, folder)))
                .Where(element => element.Content != null && gameIds.Contains(element.Content.GameId))
                .Where(element => !_userUnlinkedElementService.IsUnlinked(folder.PlatformId, Path.GetFileName(element.Path)))
                .GroupBy(element => element.Content.Id);

            var decisions = new List<ImportDecision>();

            foreach (var group in elements)
            {
                if (group.Count() > 1)
                {
                    _logger.Warn("Several elements are named like {0}, none is linked to it: {1}", group.First().Content.Game.Title, string.Join(", ", group.Select(e => e.Path)));
                    continue;
                }

                var element = group.Single();

                decisions.Add(_importDecisionMaker.GetLibraryDecision(element.Path, element.Content.Game, element.Content));
            }

            _importApprovedContents.Import(decisions, false);
        }

        private void UpdateSizes(PlatformFolder folder, List<int> gameIds)
        {
            var filesToUpdate = new List<ContentFile>();

            foreach (var file in _mediaFileService.GetFilesByGameIds(gameIds).Where(f => f.PlatformId == folder.PlatformId))
            {
                if (!_platformPathService.TryGetPath(file, out var path) || !_diskProvider.ElementExists(path))
                {
                    continue;
                }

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
        }

        public void Execute(RescanGameCommand message)
        {
            Scan(message.GameId.HasValue ? [_gameService.GetGame(message.GameId.Value)] : _gameService.GetAllGames());
        }
    }
}
