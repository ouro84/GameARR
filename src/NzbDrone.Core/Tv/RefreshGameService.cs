using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Instrumentation.Extensions;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Exceptions;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.MetadataSource;
using NzbDrone.Core.Tv.Commands;
using NzbDrone.Core.Tv.Events;

namespace NzbDrone.Core.Tv
{
    public class RefreshGameService : IExecute<RefreshGameCommand>
    {
        private readonly IProvideGameInfo _gameInfo;
        private readonly IGameService _gameService;
        private readonly IGameTranslationService _gameTranslationService;
        private readonly IRefreshContentService _refreshContentService;
        private readonly IEventAggregator _eventAggregator;
        private readonly IDiskScanService _diskScanService;
        private readonly ICheckIfGameShouldBeRefreshed _checkIfGameShouldBeRefreshed;
        private readonly IConfigService _configService;
        private readonly ICommandResultReporter _commandResultReporter;
        private readonly Logger _logger;

        public RefreshGameService(IProvideGameInfo gameInfo,
                                    IGameService gameService,
                                    IGameTranslationService gameTranslationService,
                                    IRefreshContentService refreshContentService,
                                    IEventAggregator eventAggregator,
                                    IDiskScanService diskScanService,
                                    ICheckIfGameShouldBeRefreshed checkIfGameShouldBeRefreshed,
                                    IConfigService configService,
                                    ICommandResultReporter commandResultReporter,
                                    Logger logger)
        {
            _gameInfo = gameInfo;
            _gameService = gameService;
            _gameTranslationService = gameTranslationService;
            _refreshContentService = refreshContentService;
            _eventAggregator = eventAggregator;
            _diskScanService = diskScanService;
            _checkIfGameShouldBeRefreshed = checkIfGameShouldBeRefreshed;
            _configService = configService;
            _commandResultReporter = commandResultReporter;
            _logger = logger;
        }

        private Game RefreshGameInfo(int gameId)
        {
            // Get the game before updating, that way any changes made to the game after the refresh started,
            // but before this game was refreshed won't be lost.
            var game = _gameService.GetGame(gameId);

            _logger.ProgressInfo("Updating {0}", game.Title);

            Game gameInfo;
            List<Content> contents;

            try
            {
                var tuple = _gameInfo.GetGameInfo(game.IgdbId);
                gameInfo = tuple.Item1;
                contents = tuple.Item2;
            }
            catch (GameNotFoundException)
            {
                var wasDeleted = game.Status == GameStatusType.Deleted;

                // IGDB did answer: ask again at the pace of the other games
                game.Status = GameStatusType.Deleted;
                game.LastInfoSync = DateTime.UtcNow;
                _gameService.UpdateGame(game, publishUpdatedEvent: false);

                if (!wasDeleted)
                {
                    _logger.Debug("Game marked as deleted on IGDB for {0}", game.Title);
                    _eventAggregator.PublishEvent(new GameUpdatedEvent(game));
                }

                throw;
            }

            game.Title = gameInfo.Title;
            game.Year = gameInfo.Year;
            game.TitleSlug = gameInfo.TitleSlug;
            game.TvRageId = gameInfo.TvRageId;
            game.TvMazeId = gameInfo.TvMazeId;
            game.TmdbId = gameInfo.TmdbId;
            game.ImdbId = gameInfo.ImdbId;
            game.MalIds = gameInfo.MalIds;
            game.AniListIds = gameInfo.AniListIds;
            game.AirTime = gameInfo.AirTime;
            game.Overview = gameInfo.Overview;
            game.OriginalLanguage = gameInfo.OriginalLanguage;
            game.Status = gameInfo.Status;
            game.CleanTitle = gameInfo.CleanTitle;
            game.SortTitle = gameInfo.SortTitle;
            game.LastInfoSync = DateTime.UtcNow;
            game.Runtime = gameInfo.Runtime;
            game.Images = gameInfo.Images;
            game.Network = gameInfo.Network;
            game.FirstAired = gameInfo.FirstAired;
            game.LastAired = gameInfo.LastAired;
            game.Ratings = gameInfo.Ratings;
            game.Actors = gameInfo.Actors;
            game.Genres = gameInfo.Genres;
            game.Certification = gameInfo.Certification;
            game.OriginalCountry = gameInfo.OriginalCountry;
            game.OriginalTitle = gameInfo.OriginalTitle;
            game.CleanOriginalTitle = gameInfo.CleanOriginalTitle;

            try
            {
                game.Path = new DirectoryInfo(game.Path).FullName;
                game.Path = game.Path.GetActualCasing();
            }
            catch (Exception e)
            {
                _logger.Warn(e, "Couldn't update game path for " + game.Path);
            }

            game.Ports = UpdatePorts(game, gameInfo);

            _gameService.UpdateGame(game, publishUpdatedEvent: false);
            _gameTranslationService.UpdateTranslations(game.Id, gameInfo.Translations);
            _refreshContentService.RefreshContentInfo(game, contents);

            _logger.Debug("Finished game refresh for {0}", game.Title);
            _eventAggregator.PublishEvent(new GameUpdatedEvent(game));

            return game;
        }

        private List<Port> UpdatePorts(Game game, Game gameInfo)
        {
            var ports = gameInfo.Ports.DistinctBy(s => s.PlatformId).ToList();

            foreach (var port in ports)
            {
                var existingPort = game.Ports.FirstOrDefault(s => s.PlatformId == port.PlatformId);

                if (existingPort == null)
                {
                    var monitorNewPorts = game.MonitorNewItems == NewItemMonitorTypes.All;

                    _logger.Debug("New port ({0}) for game: [{1}] {2}, setting monitored to {3}", port.PlatformId, game.IgdbId, game.Title, monitorNewPorts.ToString().ToLowerInvariant());
                    port.Monitored = monitorNewPorts;
                }
                else
                {
                    port.Monitored = existingPort.Monitored;
                }
            }

            return ports;
        }

        private void RescanGame(Game game, bool isNew, CommandTrigger trigger)
        {
            var rescanAfterRefresh = _configService.RescanAfterRefresh;

            if (isNew)
            {
                _logger.Trace("Forcing rescan of {0}. Reason: New game", game);
            }
            else if (rescanAfterRefresh == RescanAfterRefreshType.Never)
            {
                _logger.Trace("Skipping rescan of {0}. Reason: never rescan after refresh", game);
                _eventAggregator.PublishEvent(new GameScanSkippedEvent(game, GameScanSkippedReason.NeverRescanAfterRefresh));

                return;
            }
            else if (rescanAfterRefresh == RescanAfterRefreshType.AfterManual && trigger != CommandTrigger.Manual)
            {
                _logger.Trace("Skipping rescan of {0}. Reason: not after automatic scans", game);
                _eventAggregator.PublishEvent(new GameScanSkippedEvent(game, GameScanSkippedReason.RescanAfterManualRefreshOnly));

                return;
            }

            try
            {
                _diskScanService.Scan(game);
            }
            catch (Exception e)
            {
                _logger.Error(e, "Couldn't rescan game {0}", game);
            }
        }

        private void UpdateTags(Game game)
        {
            var tagsUpdated = _gameService.UpdateAutoTaggingTags(game);

            if (tagsUpdated)
            {
                _gameService.UpdateGame(game);
            }
        }

        public void Execute(RefreshGameCommand message)
        {
            var trigger = message.Trigger;
            var isNew = message.IsNewGame;

            if (message.GameIds.Any())
            {
                foreach (var gameId in message.GameIds)
                {
                    var game = _gameService.GetGame(gameId);

                    try
                    {
                        game = RefreshGameInfo(gameId);
                        UpdateTags(game);
                        RescanGame(game, isNew, trigger);
                    }
                    catch (GameNotFoundException e)
                    {
                        _logger.Error("Game '{0}' was not refreshed. {1}", game.Title, e.Message);

                        // Mark the result as indeterminate so it's not marked as a full success,
                        // but we can still process other games if needed.
                        _commandResultReporter.Report(CommandResult.Indeterminate);
                    }
                    catch (Exception e)
                    {
                        _logger.Error(e, "Couldn't refresh info for {0}", game);
                        UpdateTags(game);
                        RescanGame(game, isNew, trigger);

                        // Mark the result as indeterminate so it's not marked as a full success,
                        // but we can still process other games if needed.
                        _commandResultReporter.Report(CommandResult.Indeterminate);
                    }
                }
            }
            else
            {
                var allGames = _gameService.GetAllGames().OrderBy(c => c.SortTitle).ToList();

                foreach (var game in allGames)
                {
                    var gameLocal = game;
                    if (trigger == CommandTrigger.Manual || _checkIfGameShouldBeRefreshed.ShouldRefresh(gameLocal))
                    {
                        try
                        {
                            gameLocal = RefreshGameInfo(gameLocal.Id);
                        }
                        catch (GameNotFoundException e)
                        {
                            _logger.Error("Game '{0}' was not refreshed. {1}", gameLocal.Title, e.Message);
                            continue;
                        }
                        catch (Exception e)
                        {
                            _logger.Error(e, "Couldn't refresh info for {0}", gameLocal);
                        }

                        UpdateTags(gameLocal);
                        RescanGame(gameLocal, false, trigger);
                    }
                    else
                    {
                        _logger.Info("Skipping refresh of game: {0}", gameLocal.Title);
                        UpdateTags(gameLocal);
                        RescanGame(gameLocal, false, trigger);
                    }
                }
            }

            _eventAggregator.PublishEvent(new GameRefreshCompleteEvent());
        }
    }
}
