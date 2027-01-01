using System;
using System.Collections.Generic;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.Download;
using NzbDrone.Core.IndexerSearch;
using NzbDrone.Core.Queue;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.IndexerSearchTests
{
    [TestFixture]
    public class MissingContentSearchFixture : DbTest
    {
        [SetUp]
        public void Setup()
        {
            Mocker.SetConstant<IGameRepository>(Mocker.Resolve<GameRepository>());
            Mocker.SetConstant<IContentRepository>(Mocker.Resolve<ContentRepository>());
            Mocker.SetConstant<IContentService>(Mocker.Resolve<ContentService>());

            Mocker.GetMock<IQueueService>().Setup(s => s.GetQueue()).Returns(new List<Queue.Queue>());

            Mocker.GetMock<ISearchForReleases>()
                  .Setup(s => s.ContentSearch(It.IsAny<Content>(), It.IsAny<bool>(), It.IsAny<bool>(), It.IsAny<SearchedReleases>()))
                  .ReturnsAsync(new List<DownloadDecision>());

            Mocker.GetMock<IProcessDownloadDecisions>()
                  .Setup(s => s.ProcessDecisions(It.IsAny<List<DownloadDecision>>()))
                  .ReturnsAsync(new ProcessedDecisions(new List<DownloadDecision>(), new List<DownloadDecision>(), new List<DownloadDecision>()));
        }

        private Content GivenMissingContent(string title, bool gameMonitored)
        {
            var repository = Mocker.Resolve<IGameRepository>();
            var game = repository.Insert(new Game
            {
                Title = title,
                CleanTitle = title,
                SortTitle = title,
                TitleSlug = title,
                IgdbId = repository.Count() + 1,
                Monitored = gameMonitored
            });

            return Mocker.Resolve<IContentRepository>().Insert(new Content
            {
                GameId = game.Id,
                PlatformId = 6,
                ContentNumber = Content.BaseGameNumber,
                Title = title,
                Monitored = true,
                ReleaseDate = new DateTime(2020, 9, 17, 0, 0, 0, DateTimeKind.Utc)
            });
        }

        private void VerifySearched(params Content[] contents)
        {
            var search = Mocker.GetMock<ISearchForReleases>();

            search.Verify(v => v.ContentSearch(It.IsAny<Content>(), It.IsAny<bool>(), It.IsAny<bool>(), It.IsAny<SearchedReleases>()), Times.Exactly(contents.Length));

            foreach (var content in contents)
            {
                search.Verify(v => v.ContentSearch(It.Is<Content>(c => c.Id == content.Id), It.IsAny<bool>(), It.IsAny<bool>(), It.IsAny<SearchedReleases>()), Times.Once());
            }
        }

        [Test]
        public void should_only_search_the_given_game()
        {
            var content = GivenMissingContent("hades", true);
            GivenMissingContent("celeste", true);

            Mocker.Resolve<ContentSearchService>().Execute(new MissingContentSearchCommand(content.GameId));

            VerifySearched(content);
        }

        [Test]
        public void should_not_search_the_given_game_when_it_is_not_monitored()
        {
            var content = GivenMissingContent("hades", false);

            Mocker.Resolve<ContentSearchService>().Execute(new MissingContentSearchCommand(content.GameId));

            VerifySearched();
        }

        [Test]
        public void should_not_search_a_game_that_is_not_monitored_among_all_games()
        {
            var content = GivenMissingContent("hades", true);
            GivenMissingContent("celeste", false);

            Mocker.Resolve<ContentSearchService>().Execute(new MissingContentSearchCommand());

            VerifySearched(content);
        }
    }
}
