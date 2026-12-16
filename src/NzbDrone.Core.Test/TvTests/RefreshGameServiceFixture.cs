using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FizzWare.NBuilder;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.AutoTagging;
using NzbDrone.Core.Exceptions;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MetadataSource;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Core.Tv.Commands;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.TvTests
{
    [TestFixture]
    public class RefreshGameServiceFixture : CoreTest<RefreshGameService>
    {
        private Game _game;

        [SetUp]
        public void Setup()
        {
            var port1 = Builder<Port>.CreateNew()
                                         .With(s => s.PlatformId = 1)
                                         .Build();

            _game = Builder<Game>.CreateNew()
                                     .With(s => s.Status = GameStatusType.Continuing)
                                     .With(s => s.Language = Language.English)
                                     .With(s => s.SeasonType = SeasonType.Official)
                                     .With(s => s.Ports = new List<Port>
                                                            {
                                                                port1
                                                            })
                                     .Build();

            Mocker.GetMock<IGameService>()
                  .Setup(s => s.GetGame(_game.Id))
                  .Returns(_game);

            Mocker.GetMock<IProvideSeriesInfo>()
                  .Setup(s => s.GetSeriesInfo(It.IsAny<int>(), It.IsAny<Language>(), It.IsAny<string>()))
                  .Callback<int, Language, string>((p, _, _) => { throw new SeriesNotFoundException(p); });

            Mocker.GetMock<IAutoTaggingService>()
                .Setup(s => s.GetTagChanges(_game))
                .Returns(new AutoTaggingChanges());
        }

        private void GivenNewGameInfo(Game game)
        {
            Mocker.GetMock<IProvideSeriesInfo>()
                  .Setup(s => s.GetSeriesInfo(_game.TvdbId, Language.English, SeasonType.Official))
                  .Returns(new Tuple<Game, List<Content>>(game, new List<Content>()));
        }

        [Test]
        public void should_monitor_new_ports_automatically_if_monitor_new_items_is_all()
        {
            _game.MonitorNewItems = NewItemMonitorTypes.All;

            var newGameInfo = _game.JsonClone();
            newGameInfo.Ports.Add(Builder<Port>.CreateNew()
                                         .With(s => s.PlatformId = 2)
                                         .Build());

            GivenNewGameInfo(newGameInfo);

            Subject.Execute(new RefreshGameCommand(new List<int> { _game.Id }));

            Mocker.GetMock<IGameService>()
                .Verify(v => v.UpdateGame(It.Is<Game>(s => s.Ports.Count == 2 && s.Ports.Single(port => port.PlatformId == 2).Monitored == true), It.IsAny<bool>(), It.IsAny<bool>()));
        }

        [Test]
        public void should_not_monitor_new_ports_automatically_if_monitor_new_items_is_none()
        {
            _game.MonitorNewItems = NewItemMonitorTypes.None;

            var newGameInfo = _game.JsonClone();
            newGameInfo.Ports.Add(Builder<Port>.CreateNew()
                .With(s => s.PlatformId = 2)
                .Build());

            GivenNewGameInfo(newGameInfo);

            Subject.Execute(new RefreshGameCommand(new List<int> { _game.Id }));

            Mocker.GetMock<IGameService>()
                .Verify(v => v.UpdateGame(It.Is<Game>(s => s.Ports.Count == 2 && s.Ports.Single(port => port.PlatformId == 2).Monitored == false), It.IsAny<bool>(), It.IsAny<bool>()));
        }

        [Test]
        public void should_not_monitor_new_special_season_automatically()
        {
            var game = _game.JsonClone();
            game.Ports.Add(Builder<Port>.CreateNew()
                                         .With(s => s.PlatformId = 0)
                                         .Build());

            GivenNewGameInfo(game);

            Subject.Execute(new RefreshGameCommand(new List<int> { _game.Id }));

            Mocker.GetMock<IGameService>()
                .Verify(v => v.UpdateGame(It.Is<Game>(s => s.Ports.Count == 2 && s.Ports.Single(port => port.PlatformId == 0).Monitored == false), It.IsAny<bool>(), It.IsAny<bool>()));
        }

        [Test]
        public void should_update_tvrage_id_if_changed()
        {
            var newGameInfo = _game.JsonClone();
            newGameInfo.TvRageId = _game.TvRageId + 1;

            GivenNewGameInfo(newGameInfo);

            Subject.Execute(new RefreshGameCommand(new List<int> { _game.Id }));

            Mocker.GetMock<IGameService>()
                .Verify(v => v.UpdateGame(It.Is<Game>(s => s.TvRageId == newGameInfo.TvRageId), It.IsAny<bool>(), It.IsAny<bool>()));
        }

        [Test]
        public void should_update_tvmaze_id_if_changed()
        {
            var newGameInfo = _game.JsonClone();
            newGameInfo.TvMazeId = _game.TvMazeId + 1;

            GivenNewGameInfo(newGameInfo);

            Subject.Execute(new RefreshGameCommand(new List<int> { _game.Id }));

            Mocker.GetMock<IGameService>()
                .Verify(v => v.UpdateGame(It.Is<Game>(s => s.TvMazeId == newGameInfo.TvMazeId), It.IsAny<bool>(), It.IsAny<bool>()));
        }

        [Test]
        public void should_update_tmdb_id_if_changed()
        {
            var newGameInfo = _game.JsonClone();
            newGameInfo.TmdbId = _game.TmdbId + 1;

            GivenNewGameInfo(newGameInfo);

            Subject.Execute(new RefreshGameCommand(new List<int> { _game.Id }));

            Mocker.GetMock<IGameService>()
                .Verify(v => v.UpdateGame(It.Is<Game>(s => s.TmdbId == newGameInfo.TmdbId), It.IsAny<bool>(), It.IsAny<bool>()));
        }

        [Test]
        public void should_log_error_if_tvdb_id_not_found()
        {
            Subject.Execute(new RefreshGameCommand(new List<int> { _game.Id }));

            Mocker.GetMock<IGameService>()
                .Verify(v => v.UpdateGame(It.Is<Game>(s => s.Status == GameStatusType.Deleted), It.IsAny<bool>(), It.IsAny<bool>()), Times.Once());

            ExceptionVerification.ExpectedErrors(1);
        }

        [Test]
        public void should_mark_as_deleted_if_tvdb_id_not_found()
        {
            Subject.Execute(new RefreshGameCommand(new List<int> { _game.Id }));

            Mocker.GetMock<IGameService>()
                .Verify(v => v.UpdateGame(It.Is<Game>(s => s.Status == GameStatusType.Deleted), It.IsAny<bool>(), It.IsAny<bool>()), Times.Once());

            ExceptionVerification.ExpectedErrors(1);
        }

        [Test]
        public void should_not_remark_as_deleted_if_tvdb_id_not_found()
        {
            _game.Status = GameStatusType.Deleted;

            Subject.Execute(new RefreshGameCommand(new List<int> { _game.Id }));

            Mocker.GetMock<IGameService>()
                .Verify(v => v.UpdateGame(It.IsAny<Game>(), It.IsAny<bool>(), It.IsAny<bool>()), Times.Never());

            ExceptionVerification.ExpectedErrors(1);
        }

        [Test]
        public void should_update_if_tvdb_id_changed()
        {
            var newGameInfo = _game.JsonClone();
            newGameInfo.TvdbId = _game.TvdbId + 1;

            GivenNewGameInfo(newGameInfo);

            Subject.Execute(new RefreshGameCommand(new List<int> { _game.Id }));

            Mocker.GetMock<IGameService>()
                .Verify(v => v.UpdateGame(It.Is<Game>(s => s.TvdbId == newGameInfo.TvdbId), It.IsAny<bool>(), It.IsAny<bool>()));

            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_not_throw_if_duplicate_port_is_in_existing_info()
        {
            var newGameInfo = _game.JsonClone();
            newGameInfo.Ports.Add(Builder<Port>.CreateNew()
                                         .With(s => s.PlatformId = 2)
                                         .Build());

            _game.Ports.Add(Builder<Port>.CreateNew()
                                         .With(s => s.PlatformId = 2)
                                         .Build());

            _game.Ports.Add(Builder<Port>.CreateNew()
                                         .With(s => s.PlatformId = 2)
                                         .Build());

            GivenNewGameInfo(newGameInfo);

            Subject.Execute(new RefreshGameCommand(new List<int> { _game.Id }));

            Mocker.GetMock<IGameService>()
                  .Verify(v => v.UpdateGame(It.Is<Game>(s => s.Ports.Count == 2), It.IsAny<bool>(), It.IsAny<bool>()));
        }

        [Test]
        public void should_filter_duplicate_ports()
        {
            var newGameInfo = _game.JsonClone();
            newGameInfo.Ports.Add(Builder<Port>.CreateNew()
                                         .With(s => s.PlatformId = 2)
                                         .Build());

            newGameInfo.Ports.Add(Builder<Port>.CreateNew()
                                         .With(s => s.PlatformId = 2)
                                         .Build());

            GivenNewGameInfo(newGameInfo);

            Subject.Execute(new RefreshGameCommand(new List<int> { _game.Id }));

            Mocker.GetMock<IGameService>()
                  .Verify(v => v.UpdateGame(It.Is<Game>(s => s.Ports.Count == 2), It.IsAny<bool>(), It.IsAny<bool>()));
        }

        [Test]
        public void should_rescan_game_if_updating_fails()
        {
            Mocker.GetMock<IProvideSeriesInfo>()
                  .Setup(s => s.GetSeriesInfo(_game.Id, Language.English, SeasonType.Official))
                  .Throws(new IOException());

            Subject.Execute(new RefreshGameCommand(new List<int> { _game.Id }));

            Mocker.GetMock<IDiskScanService>()
                  .Verify(v => v.Scan(_game), Times.Once());

            ExceptionVerification.ExpectedErrors(1);
        }

        [Test]
        public void should_not_rescan_game_if_updating_fails_with_game_not_found()
        {
            Mocker.GetMock<IProvideSeriesInfo>()
                  .Setup(s => s.GetSeriesInfo(_game.Id, Language.English, SeasonType.Official))
                  .Throws(new SeriesNotFoundException(_game.Id));

            Subject.Execute(new RefreshGameCommand(new List<int> { _game.Id }));

            Mocker.GetMock<IDiskScanService>()
                  .Verify(v => v.Scan(_game), Times.Never());

            ExceptionVerification.ExpectedErrors(1);
        }

        [Test]
        public void should_update_tags_on_refreshed_game_when_refreshing_all_games()
        {
            var staleGame = Builder<Game>.CreateNew()
                                             .With(s => s.Id = _game.Id)
                                             .Build();

            GivenNewGameInfo(_game.JsonClone());

            Mocker.GetMock<IGameService>()
                  .Setup(s => s.GetAllGames())
                  .Returns(new List<Game> { staleGame });

            Mocker.GetMock<ICheckIfGameShouldBeRefreshed>()
                  .Setup(s => s.ShouldRefresh(It.IsAny<Game>()))
                  .Returns(true);

            Mocker.GetMock<IGameService>()
                  .Setup(s => s.UpdateAutoTaggingTags(It.IsAny<Game>()))
                  .Returns(true);

            Subject.Execute(new RefreshGameCommand());

            Mocker.GetMock<IGameService>()
                  .Verify(v => v.UpdateAutoTaggingTags(_game), Times.Once());

            Mocker.GetMock<IGameService>()
                  .Verify(v => v.UpdateAutoTaggingTags(staleGame), Times.Never());

            Mocker.GetMock<IGameService>()
                  .Verify(v => v.UpdateGame(staleGame, It.IsAny<bool>(), It.IsAny<bool>()), Times.Never());
        }
    }
}
