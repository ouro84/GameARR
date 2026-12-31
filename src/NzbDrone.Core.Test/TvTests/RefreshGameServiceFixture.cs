using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.AutoTagging;
using NzbDrone.Core.Exceptions;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.MetadataSource;
using NzbDrone.Core.MetadataSource.Igdb;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Core.Tv.Commands;
using NzbDrone.Core.Tv.Events;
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
                                     .With(s => s.Status = GameStatusType.Released)
                                     .With(s => s.Ports = new List<Port>
                                                            {
                                                                port1
                                                            })
                                     .Build();

            Mocker.GetMock<IGameService>()
                  .Setup(s => s.GetGame(_game.Id))
                  .Returns(_game);

            Mocker.GetMock<IProvideGameInfo>()
                  .Setup(s => s.GetGameInfo(It.IsAny<int>()))
                  .Throws(new GameNotFoundException(_game.IgdbId, "The reason."));

            Mocker.GetMock<IAutoTaggingService>()
                .Setup(s => s.GetTagChanges(_game))
                .Returns(new AutoTaggingChanges());
        }

        private void GivenNewGameInfo(Game game)
        {
            Mocker.GetMock<IProvideGameInfo>()
                  .Setup(s => s.GetGameInfo(_game.IgdbId))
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
        public void should_replace_the_other_titles_of_the_game()
        {
            _game.AlternativeTitles = [new AlternativeTitle { Title = "Removed from IGDB", CleanTitle = "removedfromigdb" }];

            var newGameInfo = _game.JsonClone();
            newGameInfo.AlternativeTitles = [new AlternativeTitle { Title = "Project Zero", CleanTitle = "projectzero" }];

            GivenNewGameInfo(newGameInfo);

            Subject.Execute(new RefreshGameCommand(new List<int> { _game.Id }));

            Mocker.GetMock<IGameService>()
                .Verify(v => v.UpdateGame(It.Is<Game>(g => g.AlternativeTitles.Single().Title == "Project Zero"), It.IsAny<bool>(), It.IsAny<bool>()));
        }

        [Test]
        public void should_mark_as_deleted_if_igdb_no_longer_has_the_game()
        {
            GameStatusType? savedStatus = null;
            DateTime? savedSync = null;

            Mocker.GetMock<IGameService>()
                  .Setup(v => v.UpdateGame(It.IsAny<Game>(), It.IsAny<bool>(), It.IsAny<bool>()))
                  .Callback<Game, bool, bool>((g, _, _) => (savedStatus, savedSync) = (g.Status, g.LastInfoSync));

            Subject.Execute(new RefreshGameCommand(new List<int> { _game.Id }));

            savedStatus.Should().Be(GameStatusType.Deleted);
            savedSync.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromMinutes(1));

            Mocker.GetMock<IEventAggregator>()
                  .Verify(v => v.PublishEvent(It.Is<GameUpdatedEvent>(e => e.Game == _game)), Times.Once());

            ExceptionVerification.ExpectedErrors(1);
        }

        [Test]
        public void should_not_announce_a_deleted_game_twice()
        {
            _game.Status = GameStatusType.Deleted;

            Subject.Execute(new RefreshGameCommand(new List<int> { _game.Id }));

            Mocker.GetMock<IEventAggregator>()
                  .Verify(v => v.PublishEvent(It.IsAny<GameUpdatedEvent>()), Times.Never());

            ExceptionVerification.ExpectedErrors(1);
        }

        [Test]
        public void should_not_mark_as_deleted_if_igdb_cannot_be_reached()
        {
            Mocker.GetMock<IProvideGameInfo>()
                  .Setup(s => s.GetGameInfo(_game.IgdbId))
                  .Throws(new IgdbException("Unable to communicate with IGDB."));

            Subject.Execute(new RefreshGameCommand(new List<int> { _game.Id }));

            _game.Status.Should().Be(GameStatusType.Released);

            Mocker.GetMock<IGameService>()
                  .Verify(v => v.UpdateGame(It.IsAny<Game>(), It.IsAny<bool>(), It.IsAny<bool>()), Times.Never());

            ExceptionVerification.ExpectedErrors(1);
        }

        [TestCase(CommandTrigger.Manual, 1)]
        [TestCase(CommandTrigger.Scheduled, 0)]
        public void should_always_refresh_every_game_when_asked_by_hand(CommandTrigger trigger, int expected)
        {
            GivenNewGameInfo(_game.JsonClone());

            Mocker.GetMock<IGameService>()
                  .Setup(s => s.GetAllGames())
                  .Returns(new List<Game> { _game });

            Mocker.GetMock<ICheckIfGameShouldBeRefreshed>()
                  .Setup(s => s.ShouldRefresh(It.IsAny<Game>()))
                  .Returns(false);

            Subject.Execute(new RefreshGameCommand { Trigger = trigger });

            Mocker.GetMock<IProvideGameInfo>()
                  .Verify(v => v.GetGameInfo(_game.IgdbId), Times.Exactly(expected));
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
            Mocker.GetMock<IProvideGameInfo>()
                  .Setup(s => s.GetGameInfo(_game.IgdbId))
                  .Throws(new IOException());

            Subject.Execute(new RefreshGameCommand(new List<int> { _game.Id }));

            Mocker.GetMock<IDiskScanService>()
                  .Verify(v => v.Scan(It.Is<List<Game>>(l => l.Contains(_game))), Times.Once());

            ExceptionVerification.ExpectedErrors(1);
        }

        // The scan reads each folder of a platform once for all the games
        [Test]
        public void should_scan_all_the_refreshed_games_at_once()
        {
            var games = new[] { 5, 6 }.Select(id => Builder<Game>.CreateNew().With(g => g.Id = id).With(g => g.IgdbId = id).With(g => g.Ports = []).Build()).ToList();

            Mocker.GetMock<IGameService>().Setup(s => s.GetGame(It.IsAny<int>())).Returns<int>(id => games.Single(g => g.Id == id));
            Mocker.GetMock<IProvideGameInfo>().Setup(s => s.GetGameInfo(It.IsAny<int>())).Throws(new IOException());

            Subject.Execute(new RefreshGameCommand([5, 6]));

            Mocker.GetMock<IDiskScanService>().Verify(v => v.Scan(It.Is<List<Game>>(l => l.SequenceEqual(games))), Times.Once());
            Mocker.GetMock<IDiskScanService>().Verify(v => v.Scan(It.IsAny<List<Game>>()), Times.Once());

            ExceptionVerification.ExpectedErrors(2);
        }

        [Test]
        public void should_not_rescan_game_if_updating_fails_with_game_not_found()
        {
            Mocker.GetMock<IProvideGameInfo>()
                  .Setup(s => s.GetGameInfo(_game.IgdbId))
                  .Throws(new GameNotFoundException(_game.IgdbId, "The reason."));

            Subject.Execute(new RefreshGameCommand(new List<int> { _game.Id }));

            Mocker.GetMock<IDiskScanService>()
                  .Verify(v => v.Scan(It.Is<List<Game>>(l => l.Contains(_game))), Times.Never());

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
