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
        private readonly IProvideSeriesInfo _seriesInfo;
        private readonly IBuildFileNames _fileNameBuilder;
        private readonly IAddGameValidator _addGameValidator;
        private readonly Logger _logger;

        public AddGameService(IGameService gameService,
                                IProvideSeriesInfo seriesInfo,
                                IBuildFileNames fileNameBuilder,
                                IAddGameValidator addGameValidator,
                                Logger logger)
        {
            _gameService = gameService;
            _seriesInfo = seriesInfo;
            _fileNameBuilder = fileNameBuilder;
            _addGameValidator = addGameValidator;
            _logger = logger;
        }

        public Game AddGame(Game newGame)
        {
            Ensure.That(newGame, () => newGame).IsNotNull();

            newGame = AddSkyhookData(newGame);
            newGame = SetPropertiesAndValidate(newGame);

            _logger.Info("Adding Game {0} Path: [{1}]", newGame, newGame.Path);
            _gameService.AddGame(newGame);

            return newGame;
        }

        public List<Game> AddGames(List<Game> newGames, bool ignoreErrors = false)
        {
            var added = DateTime.UtcNow;
            var gamesToAdd = new List<Game>();
            var existingSeriesTvdbIds = _gameService.AllSeriesTvdbIds();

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
                    var game = AddSkyhookData(s);
                    game = SetPropertiesAndValidate(game);
                    game.Added = added;
                    if (existingSeriesTvdbIds.ContainsValue(game.TvdbId))
                    {
                        _logger.Debug("TVDB ID {0} was not added due to validation failure: Series {1} already exists in database", s.TvdbId, s);
                        continue;
                    }

                    if (gamesToAdd.Any(f => f.TvdbId == game.TvdbId))
                    {
                        _logger.Trace("TVDB ID {0} was already added from another import list, not adding series {1} again", s.TvdbId, s);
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

                    _logger.Debug("Series {0} with TVDB ID {1} was not added due to validation failures. {2}", s, s.TvdbId, ex.Message);
                }
            }

            return _gameService.AddGames(gamesToAdd);
        }

        private Game AddSkyhookData(Game newGame)
        {
            Tuple<Game, List<Content>> tuple;

            try
            {
                tuple = _seriesInfo.GetSeriesInfo(newGame.TvdbId, newGame.Language, newGame.SeasonType);
            }
            catch (SeriesNotFoundException)
            {
                _logger.Error("Series {0} with TVDB ID {1} was not found, it may have been removed from TheTVDB. Path: {2}", newGame, newGame.TvdbId, newGame.Path);

                throw new ValidationException(new List<ValidationFailure>
                                              {
                                                  new ValidationFailure("TvdbId", $"A game with this ID was not found. Path: {newGame.Path}", newGame.TvdbId)
                                              });
            }

            var game = tuple.Item1;

            // If ports were passed in on the new game use them, otherwise use the ports from Skyhook
            newGame.Ports = newGame.Ports != null && newGame.Ports.Any() ? newGame.Ports : game.Ports;

            game.ApplyChanges(newGame);

            return game;
        }

        private Game SetPropertiesAndValidate(Game newGame)
        {
            if (string.IsNullOrWhiteSpace(newGame.Path))
            {
                var folderName = _fileNameBuilder.GetSeriesFolder(newGame);
                newGame.Path = Path.Combine(newGame.RootFolderPath, folderName);
            }

            newGame.CleanTitle = newGame.Title.CleanSeriesTitle();
            newGame.SortTitle = GameTitleNormalizer.Normalize(newGame.Title, newGame.TvdbId);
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
