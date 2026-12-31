using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.IndexerSearch;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.IndexerSearchTests
{
    public class ReleaseSearchServiceFixture : CoreTest<ReleaseSearchService>
    {
        private Mock<IIndexer> _mockIndexer;
        private Game _game;
        private List<Content> _contents;

        [SetUp]
        public void SetUp()
        {
            _mockIndexer = Mocker.GetMock<IIndexer>();
            _mockIndexer.SetupGet(s => s.Definition).Returns(new IndexerDefinition { Id = 1 });
            _mockIndexer.SetupGet(s => s.SupportsSearch).Returns(true);

            Mocker.GetMock<IIndexerFactory>()
                  .Setup(s => s.AutomaticSearchEnabled(true))
                  .Returns(new List<IIndexer> { _mockIndexer.Object });

            Mocker.GetMock<IMakeDownloadDecision>()
                .Setup(s => s.GetSearchDecision(It.IsAny<List<Parser.Model.ReleaseInfo>>(), It.IsAny<SearchCriteriaBase>()))
                .Returns(new List<DownloadDecision>());

            _game = Builder<Game>.CreateNew()
                .With(v => v.Monitored = true)
                .Build();

            _contents = new List<Content>();

            Mocker.GetMock<IGameService>()
                .Setup(v => v.GetGame(_game.Id))
                .Returns(_game);

            Mocker.GetMock<IContentService>()
                .Setup(v => v.GetContentsByPort(_game.Id, It.IsAny<int>()))
                .Returns<int, int>((i, j) => _contents.Where(d => d.PlatformId == j).ToList());
        }

        private void WithContent(int platformId, int contentNumber)
        {
            var content = Builder<Content>.CreateNew()
                .With(v => v.GameId == _game.Id)
                .With(v => v.Game == _game)
                .With(v => v.PlatformId, platformId)
                .With(v => v.ContentNumber, contentNumber)
                .With(v => v.ReleaseDate = new DateTime(2000 + platformId, (contentNumber % 12) + 1, 5, 0, 0, 0, DateTimeKind.Utc))
                .With(v => v.Monitored = true)
                .Build();

            _contents.Add(content);
        }

        private void WithContents()
        {
            WithContent(1, 12);
            WithContent(1, 13);

            WithContent(2, 1);
            WithContent(2, 2);
            WithContent(2, 3);
            WithContent(2, 4);

            WithContent(3, 1);
            WithContent(3, 2);

            WithContent(4, 1);
            WithContent(4, 2);
            WithContent(4, 3);

            WithContent(5, 1);

            WithContent(7, 1);
            WithContent(7, 2);
        }

        private List<SearchCriteriaBase> WatchForSearchCriteria()
        {
            var result = new List<SearchCriteriaBase>();

            _mockIndexer.Setup(v => v.Fetch(It.IsAny<SearchCriteriaBase>()))
                .Callback<SearchCriteriaBase>(s => result.Add(s))
                .ReturnsAsync(new List<Parser.Model.ReleaseInfo>());

            return result;
        }

        [Test]
        public async Task Tags_IndexerTags_GameNoTags_IndexerNotIncluded()
        {
            _mockIndexer.SetupGet(s => s.Definition).Returns(new IndexerDefinition
            {
                Id = 1,
                Tags = new HashSet<int> { 3 }
            });

            WithContents();

            var allCriteria = WatchForSearchCriteria();

            await Subject.ContentSearch(_contents.First(), true, false);

            var criteria = allCriteria.OfType<SingleContentSearchCriteria>().ToList();

            criteria.Count.Should().Be(0);
        }

        [Test]
        public async Task Tags_IndexerNoTags_GameTags_IndexerIncluded()
        {
            _mockIndexer.SetupGet(s => s.Definition).Returns(new IndexerDefinition
            {
                Id = 1
            });

            _game = Builder<Game>.CreateNew()
                .With(v => v.Monitored = true)
                .With(v => v.Tags = new HashSet<int> { 3 })
                .Build();

            Mocker.GetMock<IGameService>()
                .Setup(v => v.GetGame(_game.Id))
                .Returns(_game);

            WithContents();

            var allCriteria = WatchForSearchCriteria();

            await Subject.ContentSearch(_contents.First(), true, false);

            var criteria = allCriteria.OfType<SingleContentSearchCriteria>().ToList();

            criteria.Count.Should().Be(1);
        }

        [Test]
        public async Task Tags_IndexerAndGameTagsMatch_IndexerIncluded()
        {
            _mockIndexer.SetupGet(s => s.Definition).Returns(new IndexerDefinition
            {
                Id = 1,
                Tags = new HashSet<int> { 1, 2, 3 }
            });

            _game = Builder<Game>.CreateNew()
                .With(v => v.Monitored = true)
                .With(v => v.Tags = new HashSet<int> { 3, 4, 5 })
                .Build();

            Mocker.GetMock<IGameService>()
                .Setup(v => v.GetGame(_game.Id))
                .Returns(_game);

            WithContents();

            var allCriteria = WatchForSearchCriteria();

            await Subject.ContentSearch(_contents.First(), true, false);

            var criteria = allCriteria.OfType<SingleContentSearchCriteria>().ToList();

            criteria.Count.Should().Be(1);
        }

        [Test]
        public async Task Tags_IndexerAndGameTagsMismatch_IndexerNotIncluded()
        {
            _mockIndexer.SetupGet(s => s.Definition).Returns(new IndexerDefinition
            {
                Id = 1,
                Tags = new HashSet<int> { 1, 2, 3 }
            });

            _game = Builder<Game>.CreateNew()
                .With(v => v.Monitored = true)
                .With(v => v.Tags = new HashSet<int> { 4, 5, 6 })
                .Build();

            Mocker.GetMock<IGameService>()
                .Setup(v => v.GetGame(_game.Id))
                .Returns(_game);

            WithContents();

            var allCriteria = WatchForSearchCriteria();

            await Subject.ContentSearch(_contents.First(), true, false);

            var criteria = allCriteria.OfType<SingleContentSearchCriteria>().ToList();

            criteria.Count.Should().Be(0);
        }

        [Test]
        public async Task contentsearch_should_search_by_port_and_content_number()
        {
            WithContents();

            var allCriteria = WatchForSearchCriteria();

            await Subject.ContentSearch(_contents.First(), true, false);

            var criteria = allCriteria.OfType<SingleContentSearchCriteria>().ToList();

            criteria.Count.Should().Be(1);
            criteria[0].PlatformId.Should().Be(1);
            criteria[0].ContentNumber.Should().Be(12);
        }

        [Test]
        public async Task content_search_should_search_by_game_title()
        {
            WithContents();

            var allCriteria = WatchForSearchCriteria();

            await Subject.ContentSearch(_contents.First(), true, false);

            var criteria = allCriteria.OfType<SingleContentSearchCriteria>().ToList();

            criteria.Should().ContainSingle();
            criteria[0].SceneTitles.Should().Equal(_game.Title);
        }

        [Test]
        public async Task portsearch_should_search_port()
        {
            WithContents();

            var allCriteria = WatchForSearchCriteria();

            await Subject.PortSearch(_game.Id, 2, false, false, true, false);

            var criteria = allCriteria.OfType<PortSearchCriteria>().ToList();

            criteria.Count.Should().Be(1);
            criteria[0].PlatformId.Should().Be(2);
        }

        [Test]
        public async Task portsearch_should_search_single_content_if_port_has_only_one_content()
        {
            WithContents();

            var allCriteria = WatchForSearchCriteria();

            await Subject.PortSearch(_game.Id, 5, false, false, true, false);

            var portCriteria = allCriteria.OfType<PortSearchCriteria>().ToList();
            var contentCriteria = allCriteria.OfType<SingleContentSearchCriteria>().ToList();

            portCriteria.Should().BeEmpty();
            contentCriteria.Count.Should().Be(1);
            contentCriteria[0].PlatformId.Should().Be(5);
            contentCriteria[0].ContentNumber.Should().Be(1);
        }

        [TestCase("Chrono Trigger", new string[0], new[] { "Chrono Trigger" })]
        [TestCase("Paper Mario: The Thousand-Year Door", new[] { "Paper Mario : La Porte millénaire" }, new[] { "Paper Mario: The Thousand-Year Door", "Paper Mario : La Porte millénaire" })]
        [TestCase("Hades II", new[] { "Hades 2" }, new[] { "Hades II", "Hades 2" })]
        public async Task should_search_the_main_title_then_the_other_ones(string title, string[] otherTitles, string[] searched)
        {
            GivenTitles(title, otherTitles);

            (await SearchedTitles()).Should().Equal(searched);
        }

        [TestCase("Final Fantasy VII", "Final Fantasy VII: Advent Children")]
        [TestCase("Chrono Trigger", "BS Chrono-Trigger: Music Library")]
        [TestCase("The Legend of Zelda", "Zelda, Legend of")]
        public async Task should_not_search_a_title_that_holds_every_word_of_another(string title, string otherTitle)
        {
            GivenTitles(title, otherTitle);

            (await SearchedTitles()).Should().Equal(title);
        }

        [Test]
        public async Task should_search_three_titles_at_most()
        {
            GivenTitles("Main", "First", "Main and more", "Second", "Third");

            (await SearchedTitles()).Should().Equal("Main", "First", "Second");
        }

        private void GivenTitles(string title, params string[] otherTitles)
        {
            _game.Title = title;
            _game.AlternativeTitles = otherTitles.Select(t => new AlternativeTitle { Title = t }).ToList();
        }

        private async Task<List<string>> SearchedTitles()
        {
            WithContent(1, 1);

            var allCriteria = WatchForSearchCriteria();

            await Subject.PortSearch(_game.Id, 1, false, false, true, false);

            return allCriteria.Should().ContainSingle().Subject.SceneTitles;
        }

        [Test]
        public async Task portsearch_should_search_platform_zero_like_any_other_port()
        {
            WithContent(0, 1);
            WithContent(0, 2);

            var allCriteria = WatchForSearchCriteria();

            await Subject.PortSearch(_game.Id, 0, false, false, true, false);

            var criteria = allCriteria.OfType<PortSearchCriteria>().ToList();

            allCriteria.Should().HaveCount(1);
            criteria.Count.Should().Be(1);
            criteria[0].PlatformId.Should().Be(0);
        }

        [Test]
        public async Task portsearch_should_skip_search_if_no_contents_after_filtering()
        {
            WithContents();
            _contents.ForEach(e => e.ContentFileId = 1);

            var allCriteria = WatchForSearchCriteria();

            await Subject.PortSearch(_game.Id, 1, true, false, true, false);

            var criteria = allCriteria.OfType<PortSearchCriteria>().ToList();

            criteria.Count.Should().Be(0);
        }
    }
}
