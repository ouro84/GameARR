using System;
using System.Collections.Generic;
using System.Linq;
using FluentValidation;
using FluentValidation.Results;
using NLog;
using NzbDrone.Common.EnsureThat;
using NzbDrone.Core.Exceptions;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.MetadataSource;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Tv.Events;

namespace NzbDrone.Core.Tv
{
    public interface IAddGameService
    {
        Game AddGame(Game newGame);
        Game AddGameWithContents(Game gameInfo, List<Content> contents);
        List<Game> AddGames(List<Game> newGames, bool ignoreErrors = false);
    }

    public class AddGameService : IAddGameService
    {
        private readonly IGameService _gameService;
        private readonly IProvideGameInfo _gameInfo;
        private readonly IGameRepository _gameRepository;
        private readonly IRefreshContentService _refreshContentService;
        private readonly IEventAggregator _eventAggregator;
        private readonly Logger _logger;

        public AddGameService(IGameService gameService,
                                IProvideGameInfo gameInfo,
                                IGameRepository gameRepository,
                                IRefreshContentService refreshContentService,
                                IEventAggregator eventAggregator,
                                Logger logger)
        {
            _gameService = gameService;
            _gameInfo = gameInfo;
            _gameRepository = gameRepository;
            _refreshContentService = refreshContentService;
            _eventAggregator = eventAggregator;
            _logger = logger;
        }

        public Game AddGame(Game newGame)
        {
            Ensure.That(newGame, () => newGame).IsNotNull();

            newGame = AddGameInfo(newGame);
            newGame = SetProperties(newGame);

            _logger.Info("Adding Game {0}", newGame);
            _gameService.AddGame(newGame);

            return newGame;
        }

        // For what must be linked at once: AddGame leaves the Contents to a command that runs later, then scans the
        // folders. Here they exist on return, and neither a refresh nor a scan follows.
        public Game AddGameWithContents(Game gameInfo, List<Content> contents)
        {
            gameInfo.Added = DateTime.UtcNow;
            gameInfo.LastInfoSync = gameInfo.Added;

            _logger.Info("Adding Game {0}", gameInfo);

            var game = _gameRepository.Insert(gameInfo);

            _refreshContentService.RefreshContentInfo(game, contents);
            _eventAggregator.PublishEvent(new GameAddedEvent(game, true));
            _eventAggregator.PublishEvent(new GameUpdatedEvent(game));

            return game;
        }

        public List<Game> AddGames(List<Game> newGames, bool ignoreErrors = false)
        {
            var added = DateTime.UtcNow;
            var gamesToAdd = new List<Game>();
            var existingGameIgdbIds = _gameService.AllGameIgdbIds();

            foreach (var s in newGames)
            {
                _logger.Info("Adding Game {0}", s);

                try
                {
                    var game = AddGameInfo(s);
                    game = SetProperties(game);
                    game.Added = added;
                    if (existingGameIgdbIds.ContainsValue(game.IgdbId))
                    {
                        _logger.Debug("IGDB ID {0} was not added due to validation failure: Game {1} already exists in database", s.IgdbId, s);
                        continue;
                    }

                    if (gamesToAdd.Any(f => f.IgdbId == game.IgdbId))
                    {
                        _logger.Trace("IGDB ID {0} was already added from another import list, not adding game {1} again", s.IgdbId, s);
                        continue;
                    }

                    gamesToAdd.Add(game);
                }
                catch (ValidationException ex)
                {
                    if (!ignoreErrors)
                    {
                        throw;
                    }

                    _logger.Debug("Game {0} with IGDB ID {1} was not added due to validation failures. {2}", s, s.IgdbId, ex.Message);
                }
            }

            return _gameService.AddGames(gamesToAdd);
        }

        private Game AddGameInfo(Game newGame)
        {
            Tuple<Game, List<Content>> tuple;

            try
            {
                tuple = _gameInfo.GetGameInfo(newGame.IgdbId);
            }
            catch (GameNotFoundException e)
            {
                _logger.Error("Game {0} was not added. {1}", newGame, e.Message);

                throw new ValidationException(new List<ValidationFailure>
                                              {
                                                  new ValidationFailure("IgdbId", e.Message, newGame.IgdbId)
                                              });
            }

            var game = tuple.Item1;

            newGame.Ports = GetPorts(newGame, game);

            game.ApplyChanges(newGame);

            return game;
        }

        // IGDB decides which ports exist, the ports passed in on the new game which ones are monitored
        private static List<Port> GetPorts(Game newGame, Game gameInfo)
        {
            if (newGame.Ports != null && newGame.Ports.Any())
            {
                var monitorNewPorts = newGame.MonitorNewItems == NewItemMonitorTypes.All;

                foreach (var port in gameInfo.Ports)
                {
                    port.Monitored = newGame.Ports.FirstOrDefault(p => p.PlatformId == port.PlatformId)?.Monitored ?? monitorNewPorts;
                }
            }

            return gameInfo.Ports;
        }

        private Game SetProperties(Game newGame)
        {
            newGame.CleanTitle = newGame.Title.CleanGameTitle();
            newGame.SortTitle = GameTitleNormalizer.Normalize(newGame.Title);
            newGame.Added = DateTime.UtcNow;

            if (newGame.AddOptions != null && newGame.AddOptions.Monitor == MonitorTypes.None)
            {
                newGame.Monitored = false;
            }

            return newGame;
        }
    }
}
