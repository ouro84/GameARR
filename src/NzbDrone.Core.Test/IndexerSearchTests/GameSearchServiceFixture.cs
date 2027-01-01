using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.Download;
using NzbDrone.Core.IndexerSearch;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Platforms;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Test.Profiles.Preferences;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.IndexerSearchTests
{
    [TestFixture]
    public class GameSearchServiceFixture : CoreTest<GameSearchService>
    {
        private Game _game;
        private Platform _platform;

        [SetUp]
        public void Setup()
        {
            _game = new Game
                      {
                          Id = 1,
                          Title = "Title",
                          Monitored = true
                      };

            _platform = PreferenceProfileTestHelpers.GetPlatform();

            Mocker.GetMock<IPlatformService>().Setup(s => s.GetById(It.IsAny<int>())).Returns(_platform);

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

        private void GivenContents(params Content[] contents)
        {
            Mocker.GetMock<IContentService>()
                  .Setup(s => s.GetContentByGame(_game.Id))
                  .Returns(contents.ToList());
        }

        private void VerifySearched(int platformId, bool missingOnly, Times times)
        {
            Mocker.GetMock<ISearchForReleases>()
                  .Verify(v => v.PortSearch(_game.Id, platformId, missingOnly, true, true, false, It.IsAny<SearchedReleases>()), times);
        }

        private void Search()
        {
            Subject.Execute(new GameSearchCommand { GameId = _game.Id, Trigger = CommandTrigger.Manual });
        }

        private void VerifyNothingSearched()
        {
            Mocker.GetMock<ISearchForReleases>()
                  .Verify(v => v.PortSearch(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<bool>(), It.IsAny<bool>(), It.IsAny<bool>(), It.IsAny<bool>(), It.IsAny<SearchedReleases>()), Times.Never());

            Mocker.GetMock<ISearchForReleases>()
                  .Verify(v => v.ContentSearch(It.IsAny<Content>(), It.IsAny<bool>(), It.IsAny<bool>(), It.IsAny<SearchedReleases>()), Times.Never());
        }

        [Test]
        public void should_search_each_platform_with_a_monitored_content_once()
        {
            GivenContents(
                new Content { PlatformId = 1, Monitored = true },
                new Content { PlatformId = 1, Monitored = true },
                new Content { PlatformId = 2, Monitored = false });

            Search();

            VerifySearched(1, false, Times.Once());
            VerifySearched(2, false, Times.Never());
        }

        // A content can be monitored on its own: the flag of its port plays no part
        [Test]
        public void should_search_a_monitored_content_of_an_unmonitored_port()
        {
            _game.Ports = new List<Port>
            {
                new Port { PlatformId = 1, Monitored = false },
                new Port { PlatformId = 2, Monitored = true }
            };

            GivenContents(
                new Content { PlatformId = 1, Monitored = true },
                new Content { PlatformId = 2, Monitored = false });

            Search();

            VerifySearched(1, false, Times.Once());
            VerifySearched(2, false, Times.Never());
        }

        [Test]
        public void should_not_search_an_unmonitored_game()
        {
            _game.Monitored = false;
            GivenContents(new Content { PlatformId = 1, Monitored = true });

            Search();

            VerifyNothingSearched();
        }

        [Test]
        public void should_only_search_missing_if_profile_does_not_allow_upgrades()
        {
            _platform.PreferenceProfile.UpgradeAllowed = false;
            GivenContents(new Content { PlatformId = 1, Monitored = true });

            Search();

            VerifySearched(1, true, Times.Once());
        }

        [Test]
        public void should_start_with_lower_platforms_first()
        {
            var platformOrder = new List<int>();

            GivenContents(
                new Content { PlatformId = 3, Monitored = true },
                new Content { PlatformId = 1, Monitored = true },
                new Content { PlatformId = 2, Monitored = true });

            Mocker.GetMock<ISearchForReleases>()
                  .Setup(s => s.PortSearch(_game.Id, It.IsAny<int>(), false, true, true, false, It.IsAny<SearchedReleases>()))
                  .ReturnsAsync(new List<DownloadDecision>())
                  .Callback<int, int, bool, bool, bool, bool, SearchedReleases>((gameId, platformId, missingOnly, monitoredOnly, userInvokedSearch, interactiveSearch, searched) => platformOrder.Add(platformId));

            Search();

            platformOrder.Should().Equal(1, 2, 3);
        }
    }
}
