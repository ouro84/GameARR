using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common;
using NzbDrone.Common.Cache;
using NzbDrone.Common.Messaging;
using NzbDrone.Core.AutoTagging;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.MetadataSource;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Core.Tv.Commands;
using NzbDrone.Core.Tv.Events;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.TvTests
{
    // A port is monitored if and only if its base game is, whatever wrote one of the two flags
    [TestFixture]
    public class PortMonitoringFixture : DbTest
    {
        private const int Pc = 6;
        private const int Switch = 130;

        private Game _game;
        private PortReader _portReader;

        [SetUp]
        public void Setup()
        {
            Mocker.GetMock<IAutoTaggingService>()
                  .Setup(s => s.GetTagChanges(It.IsAny<Game>()))
                  .Returns(new AutoTaggingChanges());

            var serviceFactory = Mocker.GetMock<IServiceFactory>();
            serviceFactory.Setup(s => s.BuildAll<IHandle<GameContentsMonitoredChangedEvent>>()).Returns(GetSubscribers<GameContentsMonitoredChangedEvent>);
            serviceFactory.Setup(s => s.BuildAll<IHandle<ContentInfoRefreshedEvent>>()).Returns(GetSubscribers<ContentInfoRefreshedEvent>);
            serviceFactory.Setup(s => s.BuildAll<IHandle<ContentFileDeletedEvent>>()).Returns(GetSubscribers<ContentFileDeletedEvent>);

            Mocker.SetConstant<IEventAggregator>(Mocker.Resolve<EventAggregator>());
            Mocker.SetConstant<ICacheManager>(Mocker.Resolve<CacheManager>());
            Mocker.SetConstant<IGameRepository>(Mocker.Resolve<GameRepository>());
            Mocker.SetConstant<IContentRepository>(Mocker.Resolve<ContentRepository>());
            Mocker.SetConstant<IContentService>(Mocker.Resolve<ContentService>());
            Mocker.SetConstant<IGameService>(Mocker.Resolve<GameService>());

            _portReader = new PortReader(Mocker.Resolve<IGameRepository>());
            _game = GivenGame("Hades", new Port { PlatformId = Pc, Monitored = true }, new Port { PlatformId = Switch, Monitored = false });

            GivenContent(_game, Pc, Content.BaseGameNumber, true);
            GivenContent(_game, Switch, Content.BaseGameNumber, false);
        }

        private IEnumerable<IHandle<TEvent>> GetSubscribers<TEvent>()
            where TEvent : class, IEvent
        {
            // Like the controller that sends the game to the interface, the reader may be resolved first
            return new object[] { _portReader, Mocker.Resolve<IGameService>(), Mocker.Resolve<IContentService>() }.OfType<IHandle<TEvent>>();
        }

        private Game GivenGame(string title, params Port[] ports)
        {
            var repository = Mocker.Resolve<IGameRepository>();

            return repository.Insert(new Game
            {
                Title = title,
                CleanTitle = title.ToLowerInvariant(),
                SortTitle = title.ToLowerInvariant(),
                TitleSlug = title.ToLowerInvariant(),
                IgdbId = repository.Count() + 1,
                Monitored = true,
                Ports = ports.ToList()
            });
        }

        private Content GivenContent(Game game, int platformId, int contentNumber, bool monitored, int contentFileId = 0)
        {
            return Mocker.Resolve<IContentRepository>().Insert(NewContent(game, platformId, contentNumber, monitored, contentFileId));
        }

        private static Content NewContent(Game game, int platformId, int contentNumber, bool monitored = false, int contentFileId = 0)
        {
            return new Content
            {
                GameId = game.Id,
                PlatformId = platformId,
                ContentNumber = contentNumber,
                IgdbId = contentNumber,
                Title = game.Title,
                Monitored = monitored,
                ContentFileId = contentFileId,
                ReleaseDate = new DateTime(2020, 9, 17, 0, 0, 0, DateTimeKind.Utc)
            };
        }

        private Content GetBaseGame(int platformId)
        {
            return Mocker.Resolve<IContentRepository>().Find(_game.Id, platformId, Content.BaseGameNumber);
        }

        private bool IsContentMonitored(Content content)
        {
            return Mocker.Resolve<IContentRepository>().Get(content.Id).Monitored;
        }

        private void GivenGameInfo(Action whileAskingIgdb = null)
        {
            var gameInfo = new Game
            {
                Title = _game.Title,
                CleanTitle = _game.CleanTitle,
                SortTitle = _game.SortTitle,
                TitleSlug = _game.TitleSlug,
                IgdbId = _game.IgdbId,
                Ports = [new Port { PlatformId = Pc, Monitored = true }, new Port { PlatformId = Switch, Monitored = true }]
            };

            Mocker.GetMock<IProvideGameInfo>()
                  .Setup(s => s.GetGameInfo(_game.IgdbId))
                  .Callback(() => whileAskingIgdb?.Invoke())
                  .Returns(new Tuple<Game, List<Content>>(gameInfo, [NewContent(_game, Pc, Content.BaseGameNumber), NewContent(_game, Switch, Content.BaseGameNumber)]));

            Mocker.SetConstant<IRefreshContentService>(Mocker.Resolve<RefreshContentService>());
        }

        private void GivenTagChange()
        {
            Mocker.GetMock<IAutoTaggingService>()
                  .Setup(s => s.GetTagChanges(It.Is<Game>(g => !g.Tags.Contains(1))))
                  .Returns(new AutoTaggingChanges { TagsToAdd = [1] });
        }

        private void RefreshGame()
        {
            Mocker.Resolve<RefreshGameService>().Execute(new RefreshGameCommand([_game.Id]));
        }

        private void VerifyMonitored(int platformId, bool monitored)
        {
            var port = Mocker.Resolve<IGameRepository>().Get(_game.Id).Ports.Single(p => p.PlatformId == platformId);

            GetBaseGame(platformId).Monitored.Should().Be(monitored, "the base game on platform {0}", platformId);
            port.Monitored.Should().Be(monitored, "the port on platform {0}", platformId);
        }

        [Test]
        public void port_should_follow_its_base_game_changed_alone()
        {
            Mocker.Resolve<IContentService>().SetContentMonitored(GetBaseGame(Pc).Id, false);
            Mocker.Resolve<IContentService>().SetContentMonitored(GetBaseGame(Switch).Id, true);

            VerifyMonitored(Pc, false);
            VerifyMonitored(Switch, true);
        }

        [Test]
        public void ports_should_follow_base_games_changed_together()
        {
            Mocker.Resolve<IContentService>().SetMonitored([GetBaseGame(Pc).Id, GetBaseGame(Switch).Id], true);

            VerifyMonitored(Pc, true);
            VerifyMonitored(Switch, true);
        }

        [Test]
        public void dlc_should_keep_its_flag_when_the_base_game_changes_alone()
        {
            var monitoredDlc = GivenContent(_game, Pc, 2, true);
            var unmonitoredDlc = GivenContent(_game, Switch, 2, false);

            Mocker.Resolve<IContentService>().SetContentMonitored(GetBaseGame(Pc).Id, false);
            Mocker.Resolve<IContentService>().SetContentMonitored(GetBaseGame(Switch).Id, true);

            VerifyMonitored(Pc, false);
            VerifyMonitored(Switch, true);
            IsContentMonitored(monitoredDlc).Should().BeTrue();
            IsContentMonitored(unmonitoredDlc).Should().BeFalse();
        }

        [Test]
        public void port_should_not_follow_its_dlc()
        {
            var dlc = GivenContent(_game, Switch, 2, false);

            Mocker.Resolve<IContentService>().SetContentMonitored(dlc.Id, true);

            VerifyMonitored(Switch, false);
        }

        [Test]
        public void interface_should_receive_the_new_state_of_the_port()
        {
            Mocker.Resolve<IContentService>().SetContentMonitored(GetBaseGame(Pc).Id, false);

            _portReader.MonitoredPlatformIds.Should().NotBeNull().And.BeEmpty();
        }

        [Test]
        public void base_game_should_follow_its_port()
        {
            var dlc = GivenContent(_game, Pc, 2, true);
            var game = Mocker.Resolve<IGameService>().GetGame(_game.Id);

            game.Ports.ForEach(p => p.Monitored = !p.Monitored);
            Mocker.Resolve<IGameService>().UpdateGame(game);

            VerifyMonitored(Pc, false);
            VerifyMonitored(Switch, true);
            IsContentMonitored(dlc).Should().BeFalse();
        }

        [TestCase(MonitorTypes.All, true)]
        [TestCase(MonitorTypes.Future, false)]
        [TestCase(MonitorTypes.Missing, true)]
        [TestCase(MonitorTypes.Existing, false)]
        [TestCase(MonitorTypes.Recent, false)]
        [TestCase(MonitorTypes.None, false)]
        public void port_should_follow_its_base_game_when_an_option_is_applied(MonitorTypes monitor, bool monitored)
        {
            var game = Mocker.Resolve<IGameService>().GetGame(_game.Id);
            game.Status = GameStatusType.Released;

            Mocker.Resolve<ContentMonitoredService>().SetContentMonitoredStatus(game, new MonitoringOptions { Monitor = monitor });

            VerifyMonitored(Pc, monitored);
            VerifyMonitored(Switch, monitored);
        }

        [Test]
        public void bulk_edit_should_not_bring_back_the_old_state_of_a_port()
        {
            var games = Mocker.Resolve<IGameService>().GetGames([_game.Id]);

            Mocker.Resolve<IContentService>().SetContentMonitored(GetBaseGame(Pc).Id, false);
            Mocker.Resolve<IGameService>().UpdateGames(games);

            VerifyMonitored(Pc, false);
            games.Single().Ports.Single(p => p.PlatformId == Pc).Monitored.Should().BeFalse();
        }

        [TestCase(DeleteMediaFileReason.Manual, false)]
        [TestCase(DeleteMediaFileReason.Upgrade, true)]
        public void port_should_follow_its_base_game_when_its_file_is_deleted(DeleteMediaFileReason reason, bool monitored)
        {
            GivenLinkedFile();

            Mocker.Resolve<IEventAggregator>().PublishEvent(new ContentFileDeletedEvent(new ContentFile { Id = 1, GameId = _game.Id }, reason));

            VerifyMonitored(Pc, monitored);
        }

        [Test]
        public void port_should_follow_its_base_game_when_its_file_is_missing_from_disk()
        {
            GivenLinkedFile();

            Mocker.Resolve<IEventAggregator>().PublishEvent(new ContentFileDeletedEvent(new ContentFile { Id = 1, GameId = _game.Id }, DeleteMediaFileReason.MissingFromDisk));
            ((ContentService)Mocker.Resolve<IContentService>()).HandleAsync(new GameScannedEvent(_game));

            VerifyMonitored(Pc, false);
        }

        private void GivenLinkedFile()
        {
            Mocker.GetMock<IConfigService>().SetupGet(s => s.AutoUnmonitorPreviouslyDownloadedContents).Returns(true);

            Mocker.Resolve<IContentRepository>().SetFileId(GetBaseGame(Pc), 1);
        }

        [Test]
        public void new_base_game_should_follow_its_port()
        {
            Mocker.Resolve<IContentRepository>().DeleteMany([GetBaseGame(Pc), GetBaseGame(Switch)]);
            _game.AddOptions = new AddGameOptions();
            Mocker.Resolve<IGameRepository>().Update(_game);
            GivenGameInfo();

            RefreshGame();

            VerifyMonitored(Pc, true);
            VerifyMonitored(Switch, false);
        }

        [Test]
        public void port_should_follow_its_base_game_unmonitored_by_a_refresh()
        {
            Mocker.Resolve<IContentRepository>().DeleteMany([GetBaseGame(Pc), GetBaseGame(Switch)]);
            GivenGameInfo();
            GivenTagChange();

            RefreshGame();

            VerifyMonitored(Pc, false);
            VerifyMonitored(Switch, false);

            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void refresh_should_keep_a_change_made_while_igdb_answers()
        {
            GivenGameInfo(() => Mocker.Resolve<IContentService>().SetMonitored([GetBaseGame(Switch).Id], true));
            GivenTagChange();

            RefreshGame();

            VerifyMonitored(Pc, true);
            VerifyMonitored(Switch, true);
        }

        private class PortReader : IHandle<GameContentsMonitoredChangedEvent>
        {
            private readonly IGameRepository _gameRepository;

            public PortReader(IGameRepository gameRepository)
            {
                _gameRepository = gameRepository;
            }

            public List<int> MonitoredPlatformIds { get; private set; }

            public void Handle(GameContentsMonitoredChangedEvent message)
            {
                MonitoredPlatformIds = _gameRepository.Get(message.GameIds.Single()).Ports.Where(p => p.Monitored).Select(p => p.PlatformId).ToList();
            }
        }
    }
}
