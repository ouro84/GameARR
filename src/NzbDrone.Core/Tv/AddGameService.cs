using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FluentValidation;
using FluentValidation.Results;
using NLog;
using NzbDrone.Common.EnsureThat;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Exceptions;
using NzbDrone.Core.MetadataSource;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Parser;

namespace NzbDrone.Core.Tv
{
    public interface IAddGameService
    {
        Game AddGame(Game newGame);
        List<Game> AddGames(List<Game> newGames, bool ignoreErrors = false);
    }

    public class AddGameService : IAddGameService
    {
        private readonly IGameService _gameService;
        private readonly IProvideGameInfo _gameInfo;
        private readonly IBuildFileNames _fileNameBuilder;
        private readonly IAddGameValidator _addGameValidator;
        private readonly Logger _logger;

        public AddGameService(IGameService gameService,
                                IProvideGameInfo gameInfo,
                                IBuildFileNames fileNameBuilder,
                                IAddGameValidator addGameValidator,
                                Logger logger)
        {
            _gameService = gameService;
            _gameInfo = gameInfo;
            _fileNameBuilder = fileNameBuilder;
            _addGameValidator = addGameValidator;
            _logger = logger;
        }

        public Game AddGame(Game newGame)
        {
            Ensure.That(newGame, () => newGame).IsNotNull();

            newGame = AddGameInfo(newGame);
            newGame = SetPropertiesAndValidate(newGame);

            _logger.Info("Adding Game {0} Path: [{1}]", newGame, newGame.Path);
            _gameService.AddGame(newGame);

            return newGame;
        }

        public List<Game> AddGames(List<Game> newGames, bool ignoreErrors = false)
        {
            var added = DateTime.UtcNow;
            var gamesToAdd = new List<Game>();
            var existingGameIgdbIds = _gameService.AllGameIgdbIds();

            foreach (var s in newGames)
            {
                if (s.Path.IsNullOrWhiteSpace())
                {
                    _logger.Info("Adding Game {0} Root Folder Path: [{1}]", s, s.RootFolderPath);
                }
                else
                {
                    _logger.Info("Adding Game {0} Path: [{1}]", s, s.Path);
                }

                try
                {
                    var game = AddGameInfo(s);
                    game = SetPropertiesAndValidate(game);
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
                _logger.Error("Game {0} was not added. {1} Path: {2}", newGame, e.Message, newGame.Path);

                throw new ValidationException(new List<ValidationFailure>
                                              {
                                                  new ValidationFailure("IgdbId", $"{e.Message} Path: {newGame.Path}", newGame.IgdbId)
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

        private Game SetPropertiesAndValidate(Game newGame)
        {
            if (string.IsNullOrWhiteSpace(newGame.Path))
            {
                var folderName = _fileNameBuilder.GetSeriesFolder(newGame);
                newGame.Path = Path.Combine(newGame.RootFolderPath, folderName);
            }

            newGame.CleanTitle = newGame.Title.CleanGameTitle();
            newGame.SortTitle = GameTitleNormalizer.Normalize(newGame.Title);
            newGame.Added = DateTime.UtcNow;

            if (newGame.AddOptions != null && newGame.AddOptions.Monitor == MonitorTypes.None)
            {
                newGame.Monitored = false;
            }

            var validationResult = _addGameValidator.Validate(newGame);

            if (!validationResult.IsValid)
            {
                throw new ValidationException(validationResult.Errors);
            }

            return newGame;
        }
    }
}
