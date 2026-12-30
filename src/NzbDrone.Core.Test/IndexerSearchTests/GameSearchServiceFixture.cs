using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.Download;
using NzbDrone.Core.IndexerSearch;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.IndexerSearchTests
{
    [TestFixture]
    public class GameSearchServiceFixture : CoreTest<GameSearchService>
    {
        private Game _game;

        [SetUp]
        public void Setup()
        {
            _game = new Game
                      {
                          Id = 1,
                          Title = "Title",
                          Ports = new List<Port>(),
                          QualityProfile = new LazyLoaded<QualityProfile>(Builder<QualityProfile>.CreateNew().With(q => q.UpgradeAllowed = true).Build())
                      };

            Mocker.GetMock<IGameService>()
                  .Setup(s => s.GetGame(It.IsAny<int>()))
                  .Returns(_game);

            Mocker.GetMock<ISearchForReleases>()
                  .Setup(s => s.PortSearch(_game.Id, It.IsAny<int>(), false, false, true, false, It.IsAny<SearchedReleases>()))
                  .ReturnsAsync(new List<DownloadDecision>());

            Mocker.GetMock<IProcessDownloadDecisions>()
                  .Setup(s => s.ProcessDecisions(It.IsAny<List<DownloadDecision>>()))
                  .ReturnsAsync(new ProcessedDecisions(new List<DownloadDecision>(), new List<DownloadDecision>(), new List<DownloadDecision>()));
        }

        [Test]
        public void should_only_include_monitored_ports()
        {
            _game.Ports = new List<Port>
                              {
                                  new Port { PlatformId = 0, Monitored = false },
                                  new Port { PlatformId = 1, Monitored = true }
                              };

            Subject.Execute(new GameSearchCommand { GameId = _game.Id, Trigger = CommandTrigger.Manual });

            Mocker.GetMock<ISearchForReleases>()
                .Verify(v => v.PortSearch(_game.Id, It.IsAny<int>(), false, true, true, false, It.IsAny<SearchedReleases>()), Times.Exactly(_game.Ports.Count(s => s.Monitored)));
        }

        [Test]
        public void should_only_search_missing_if_profile_does_not_allow_upgrades()
        {
            _game.Ports = new List<Port>
            {
                new Port { PlatformId = 0, Monitored = false },
                new Port { PlatformId = 1, Monitored = true }
            };

            _game.QualityProfile.Value.UpgradeAllowed = false;

            Subject.Execute(new GameSearchCommand { GameId = _game.Id, Trigger = CommandTrigger.Manual });

            Mocker.GetMock<ISearchForReleases>()
                .Verify(v => v.PortSearch(_game.Id, It.IsAny<int>(), true, true, true, false, It.IsAny<SearchedReleases>()), Times.Exactly(_game.Ports.Count(s => s.Monitored)));
        }

        [Test]
        public void should_start_with_lower_ports_first()
        {
            var portOrder = new List<int>();

            _game.Ports = new List<Port>
                              {
                                  new Port { PlatformId = 3, Monitored = true },
                                  new Port { PlatformId = 1, Monitored = true },
                                  new Port { PlatformId = 2, Monitored = true }
                              };

            Mocker.GetMock<ISearchForReleases>()
                  .Setup(s => s.PortSearch(_game.Id, It.IsAny<int>(), false, true, true, false, It.IsAny<SearchedReleases>()))
                  .ReturnsAsync(new List<DownloadDecision>())
                  .Callback<int, int, bool, bool, bool, bool, SearchedReleases>((gameId, platformId, missingOnly, monitoredOnly, userInvokedSearch, interactiveSearch, searched) => portOrder.Add(platformId));

            Subject.Execute(new GameSearchCommand { GameId = _game.Id, Trigger = CommandTrigger.Manual });

            portOrder.First().Should().Be(_game.Ports.OrderBy(s => s.PlatformId).First().PlatformId);
        }
    }
}
