using System.Collections.Generic;
using System.Linq;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.Download;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.IndexerSearch;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Platforms;
using NzbDrone.Core.Queue;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Test.Profiles.Preferences;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.IndexerSearchTests
{
    [TestFixture]
    public class SearchOncePerTitleFixture : CoreTest
    {
        private Mock<IIndexer> _indexer;
        private Game _game;
        private List<Content> _contents;

        [SetUp]
        public void SetUp()
        {
            _game = new Game
            {
                Id = 1,
                Title = "Okami",
                Monitored = true,
                Tags = new HashSet<int>(),
                Ports = new List<Port>
                {
                    new() { PlatformId = 1, Monitored = true },
                    new() { PlatformId = 2, Monitored = true },
                    new() { PlatformId = 3, Monitored = true }
                }
            };

            // Two contents on the first port, one on each of the others
            _contents = new[] { 1, 1, 2, 3 }
                .Select((platformId, i) => new Content { Id = i + 1, GameId = 1, PlatformId = platformId, ContentNumber = i + 1, Monitored = true })
                .ToList();

            _indexer = Mocker.GetMock<IIndexer>();
            _indexer.SetupGet(s => s.Definition).Returns(new IndexerDefinition { Id = 1 });
            _indexer.Setup(s => s.Fetch(It.IsAny<SearchCriteriaBase>())).ReturnsAsync(new List<ReleaseInfo>());

            Mocker.GetMock<IIndexerFactory>()
                  .Setup(s => s.AutomaticSearchEnabled(true))
                  .Returns(new List<IIndexer> { _indexer.Object });

            Mocker.GetMock<IMakeDownloadDecision>()
                  .Setup(s => s.GetSearchDecision(It.IsAny<List<ReleaseInfo>>(), It.IsAny<SearchCriteriaBase>()))
                  .Returns(new List<DownloadDecision>());

            Mocker.GetMock<IGameService>().Setup(s => s.GetGame(1)).Returns(_game);
            Mocker.GetMock<IPlatformService>().Setup(s => s.GetById(It.IsAny<int>())).Returns<int>(PreferenceProfileTestHelpers.GetPlatform);

            Mocker.GetMock<IContentService>()
                  .Setup(s => s.GetContentsByPort(1, It.IsAny<int>()))
                  .Returns<int, int>((_, platformId) => _contents.Where(c => c.PlatformId == platformId).ToList());

            Mocker.GetMock<IContentService>()
                  .Setup(s => s.GetContent(It.IsAny<int>()))
                  .Returns<int>(id => _contents.Single(c => c.Id == id));

            Mocker.GetMock<IContentService>()
                  .Setup(s => s.GetContentByGame(1))
                  .Returns(() => _contents);

            Mocker.GetMock<IContentService>()
                  .Setup(s => s.ContentsWithoutFiles(It.IsAny<PagingSpec<Content>>(), It.IsAny<HashSet<int>>()))
                  .Returns<PagingSpec<Content>, HashSet<int>>((pagingSpec, _) =>
                  {
                      pagingSpec.Records = _contents;
                      return pagingSpec;
                  });

            Mocker.GetMock<IQueueService>().Setup(s => s.GetQueue()).Returns(new List<Queue.Queue>());

            Mocker.GetMock<IProcessDownloadDecisions>()
                  .Setup(s => s.ProcessDecisions(It.IsAny<List<DownloadDecision>>()))
                  .ReturnsAsync(new ProcessedDecisions(new List<DownloadDecision>(), new List<DownloadDecision>(), new List<DownloadDecision>()));

            Mocker.SetConstant<ISearchForReleases>(Mocker.Resolve<ReleaseSearchService>());
        }

        private void VerifySearchCount(int count)
        {
            var searches = _indexer.Invocations.Count(i => i.Method.Name == nameof(IIndexer.Fetch));

            Assert.That(searches, Is.EqualTo(count));
        }

        [Test]
        public void game_search_should_search_indexer_once()
        {
            Mocker.Resolve<GameSearchService>().Execute(new GameSearchCommand { GameId = 1, Trigger = CommandTrigger.Unspecified });

            VerifySearchCount(1);
        }

        [Test]
        public void content_search_should_search_indexer_once()
        {
            Mocker.Resolve<ContentSearchService>().Execute(new ContentSearchCommand(new List<int> { 1, 2, 3 }));

            VerifySearchCount(1);
        }

        [Test]
        public void missing_content_search_should_search_indexer_once_per_game()
        {
            Mocker.Resolve<ContentSearchService>().Execute(new MissingContentSearchCommand { GameId = 1, Monitored = true });

            VerifySearchCount(1);
        }

        [Test]
        public void next_search_should_search_indexer_again()
        {
            var service = Mocker.Resolve<GameSearchService>();

            service.Execute(new GameSearchCommand { GameId = 1 });
            service.Execute(new GameSearchCommand { GameId = 1 });

            VerifySearchCount(2);
        }
    }
}
