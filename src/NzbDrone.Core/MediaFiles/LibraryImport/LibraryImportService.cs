using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Exceptions;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Instrumentation.Extensions;
using NzbDrone.Core.MediaFiles.ContentImport;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.MetadataSource;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Platforms;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.MediaFiles.LibraryImport
{
    public interface ILibraryImportService
    {
        LibraryFolder GetFolder(int platformId, bool includeFolderSizes);
    }

    // Links what the folders of the Platforms already hold to the Games that the user chose. Nothing on disk is moved,
    // renamed, written or deleted, and nothing is linked that was not in the command.
    public class LibraryImportService : ILibraryImportService, IExecute<LibraryImportCommand>
    {
        private readonly IPlatformService _platformService;
        private readonly IPlatformPathService _platformPathService;
        private readonly ILibraryElementService _libraryElementService;
        private readonly IDiskElementService _diskElementService;
        private readonly IDiskProvider _diskProvider;
        private readonly IGameService _gameService;
        private readonly IContentService _contentService;
        private readonly IAddGameService _addGameService;
        private readonly IRefreshGameService _refreshGameService;
        private readonly IProvideGameInfo _gameInfo;
        private readonly IMakeImportDecision _importDecisionMaker;
        private readonly IImportApprovedContents _importApprovedContents;
        private readonly IEventAggregator _eventAggregator;
        private readonly ICommandResultReporter _commandResultReporter;
        private readonly Logger _logger;

        public LibraryImportService(IPlatformService platformService,
                                    IPlatformPathService platformPathService,
                                    ILibraryElementService libraryElementService,
                                    IDiskElementService diskElementService,
                                    IDiskProvider diskProvider,
                                    IGameService gameService,
                                    IContentService contentService,
                                    IAddGameService addGameService,
                                    IRefreshGameService refreshGameService,
                                    IProvideGameInfo gameInfo,
                                    IMakeImportDecision importDecisionMaker,
                                    IImportApprovedContents importApprovedContents,
                                    IEventAggregator eventAggregator,
                                    ICommandResultReporter commandResultReporter,
                                    Logger logger)
        {
            _platformService = platformService;
            _platformPathService = platformPathService;
            _libraryElementService = libraryElementService;
            _diskElementService = diskElementService;
            _diskProvider = diskProvider;
            _gameService = gameService;
            _contentService = contentService;
            _addGameService = addGameService;
            _refreshGameService = refreshGameService;
            _gameInfo = gameInfo;
            _importDecisionMaker = importDecisionMaker;
            _importApprovedContents = importApprovedContents;
            _eventAggregator = eventAggregator;
            _commandResultReporter = commandResultReporter;
            _logger = logger;
        }

        public LibraryFolder GetFolder(int platformId, bool includeFolderSizes)
        {
            var folder = new LibraryFolder
            {
                PlatformId = platformId,
                UnusableReason = _platformPathService.FindUnusableReason(platformId)
            };

            if (folder.UnusableReason == null)
            {
                folder.Elements = FindUnlinked(platformId)
                    .Select(element => MapElement(element, platformId, includeFolderSizes))
                    .OrderBy(element => element.Name, StringComparer.OrdinalIgnoreCase)
                    .ToList();
            }

            return folder;
        }

        public void Execute(LibraryImportCommand message)
        {
            // Each folder is read once, whatever the number of its elements
            var foundElements = new Dictionary<int, List<DiskElement>>();
            var addedGameIds = new HashSet<int>();

            foreach (var element in message.Elements)
            {
                element.Result = LibraryImportResult.Pending;
                element.Reason = null;
            }

            foreach (var element in message.Elements)
            {
                _logger.ProgressInfo("Importing {0}", element.Name);

                element.Reason = TryImport(element, foundElements, addedGameIds);
                element.Result = element.Reason == null ? LibraryImportResult.Imported : LibraryImportResult.Failed;
            }

            var importedCount = message.Elements.Count(element => element.Result == LibraryImportResult.Imported);

            _logger.ProgressInfo("Imported {0} of {1} elements", importedCount, message.Elements.Count);

            if (importedCount < message.Elements.Count)
            {
                _commandResultReporter.Report(importedCount == 0 ? CommandResult.Unsuccessful : CommandResult.Indeterminate);
            }
        }

        // Null once the element is linked. A failure does not stop the others.
        private string TryImport(LibraryImportElement element, Dictionary<int, List<DiskElement>> foundElements, HashSet<int> addedGameIds)
        {
            try
            {
                Import(element, foundElements, addedGameIds);

                return null;
            }
            catch (NzbDroneException ex)
            {
                _logger.Warn("'{0}' was not imported. {1}", element.Name, ex.Message);

                return ex.Message;
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "'{0}' was not imported", element.Name);

                return ex.Message;
            }
        }

        private void Import(LibraryImportElement element, Dictionary<int, List<DiskElement>> foundElements, HashSet<int> addedGameIds)
        {
            var path = FindPath(element, foundElements);
            var game = _gameService.FindByIgdbId(element.IgdbId);
            var content = game == null ? null : FindBaseGame(game, element.PlatformId);

            if (content?.HasFile == true)
            {
                throw new LibraryImportException($"{game.Title} already has a file or a folder on {GetPlatformName(element.PlatformId)}");
            }

            if (content != null)
            {
                Link(path, game, content, addedGameIds);
                return;
            }

            // First, as nothing is added to the library for an element that cannot be linked
            EnsureIsGame(path, element.PlatformId);

            if (game != null)
            {
                game = _refreshGameService.RefreshGameInfo(game.Id);
                EnsurePort(game, element.PlatformId);
                Link(path, game, FindBaseGame(game, element.PlatformId), addedGameIds);
                return;
            }

            game = AddGame(element);
            addedGameIds.Add(game.Id);

            try
            {
                Link(path, game, FindBaseGame(game, element.PlatformId), addedGameIds);
            }
            catch (NzbDroneException ex)
            {
                throw new LibraryImportException($"{ex.Message}. {game.Title} was added to the library, and is not monitored");
            }
            finally
            {
                // What follows an addition once the folders are scanned: here, no scan chooses for the user
                _eventAggregator.PublishEvent(new GameScanSkippedEvent(_gameService.GetGame(game.Id), GameScanSkippedReason.LibraryImport));
            }
        }

        // The name comes from the interface: it only chooses among what the folder holds and that no Game has
        private string FindPath(LibraryImportElement element, Dictionary<int, List<DiskElement>> foundElements)
        {
            _platformPathService.EnsureUsable(element.PlatformId);

            if (!ElementName.IsValid(element.Name))
            {
                throw new LibraryImportException("It is not the name of a file or a folder");
            }

            if (!foundElements.TryGetValue(element.PlatformId, out var elements))
            {
                elements = FindUnlinked(element.PlatformId);
                foundElements.Add(element.PlatformId, elements);
            }

            var key = ElementName.GetKey(element.Name);
            var foundElement = elements.FirstOrDefault(e => ElementName.GetKey(Path.GetFileName(e.Path)) == key);
            var path = foundElement?.Path ?? _platformPathService.GetPath(element.PlatformId, element.Name);

            // Linked before the folder was read, or by this import
            if (_libraryElementService.FindLinkRefusal(path, []) is { } refusal)
            {
                throw new LibraryImportException(refusal);
            }

            if (foundElement == null || !_diskProvider.ElementExists(path, foundElement.IsFolder))
            {
                throw new LibraryImportException($"No game has this name in the folder of {GetPlatformName(element.PlatformId)}");
            }

            return path;
        }

        private void EnsureIsGame(string path, int platformId)
        {
            var rejection = _diskElementService.FindInLibrary(path, _platformService.GetById(platformId).Key).Rejection;

            if (rejection != null)
            {
                throw new LibraryImportException(rejection.Message);
            }
        }

        // Without any monitoring: nothing of it can be downloaded before its element is linked, nor if that fails
        private Game AddGame(LibraryImportElement element)
        {
            var (game, contents) = _gameInfo.GetGameInfo(element.IgdbId);

            EnsurePort(game, element.PlatformId);

            game.Monitored = false;
            game.Ports.ForEach(port => port.Monitored = false);
            game.MonitorNewItems = NewItemMonitorTypes.None;
            game.AddOptions = new AddGameOptions { Monitor = MonitorTypes.Skip };

            return _addGameService.AddGameWithContents(game, contents);
        }

        // IGDB decides which Ports exist: the next refresh would remove any other one, with its link
        private void EnsurePort(Game game, int platformId)
        {
            if (game.Ports.All(port => port.PlatformId != platformId))
            {
                throw new LibraryImportException($"IGDB does not list {game.Title} on {GetPlatformName(platformId)}");
            }
        }

        private void Link(string path, Game game, Content content, HashSet<int> addedGameIds)
        {
            content.Game = game;

            var decision = _importDecisionMaker.GetLibraryDecision(path, game, content);
            var result = _importApprovedContents.Import([decision], false).Single();

            if (result.Result != ImportResultType.Imported)
            {
                throw new LibraryImportException(string.Join(". ", result.Errors));
            }

            if (addedGameIds.Contains(game.Id))
            {
                Monitor(game.Id, content.PlatformId);
            }
        }

        // Only the Port whose element is now linked. The monitoring of a Game that the library already had belongs to the user.
        private void Monitor(int gameId, int platformId)
        {
            var game = _gameService.GetGame(gameId);

            game.Monitored = true;
            game.Ports.Single(port => port.PlatformId == platformId).Monitored = true;

            _gameService.UpdateGame(game);
        }

        private List<DiskElement> FindUnlinked(int platformId)
        {
            return _libraryElementService.FindUnlinked(_platformService.GetFolders().Single(folder => folder.PlatformId == platformId));
        }

        private Content FindBaseGame(Game game, int platformId)
        {
            return _contentService.FindContent(game.Id, platformId, Content.BaseGameNumber);
        }

        private string GetPlatformName(int platformId)
        {
            return _platformService.GetById(platformId).Name;
        }

        private LibraryElement MapElement(DiskElement element, int platformId, bool includeFolderSizes)
        {
            var name = Path.GetFileName(element.Path);
            var nameTitle = ElementName.GetTitle(name, element.IsFolder);
            var fullTitle = GameReleaseParser.Parse(nameTitle)?.GameTitle ?? nameTitle;
            var (title, year) = GameTitleYear.Split(fullTitle);
            var game = FindGame(fullTitle, title, year);

            return new LibraryElement
            {
                Name = name,
                IsFolder = element.IsFolder,
                Size = element.IsFolder && !includeFolderSizes ? null : FindSize(element.Path),
                Title = title,
                Year = year,
                GameId = game?.Id,
                HasFile = game != null && FindBaseGame(game, platformId)?.HasFile == true
            };
        }

        // The year can belong to the title
        private Game FindGame(string fullTitle, string title, int? year)
        {
            var games = _gameService.FindAllByTitle(fullTitle);

            if (games.Empty() && year != null)
            {
                games = _gameService.FindAllByTitle(title).Where(game => game.Year == year).ToList();
            }

            return games.Count == 1 ? games.Single() : null;
        }

        private long? FindSize(string path)
        {
            try
            {
                return _diskProvider.GetElementSize(path);
            }
            catch (IOException ex)
            {
                _logger.Debug(ex, "Unable to read the size of {0}", path);

                return null;
            }
        }
    }
}
