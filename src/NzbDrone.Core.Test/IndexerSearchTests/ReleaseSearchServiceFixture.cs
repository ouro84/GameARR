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
        private Game _series;
        private List<Content> _episodes;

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

            _series = Builder<Game>.CreateNew()
                .With(v => v.Monitored = true)
                .Build();

            _episodes = new List<Content>();

            Mocker.GetMock<IGameService>()
                .Setup(v => v.GetGame(_series.Id))
                .Returns(_series);

            Mocker.GetMock<IContentService>()
                .Setup(v => v.GetContentsByPort(_series.Id, It.IsAny<int>()))
                .Returns<int, int>((i, j) => _episodes.Where(d => d.PlatformId == j).ToList());
        }

        private void WithEpisode(int seasonNumber, int episodeNumber)
        {
            var episode = Builder<Content>.CreateNew()
                .With(v => v.GameId == _series.Id)
                .With(v => v.Game == _series)
                .With(v => v.PlatformId, seasonNumber)
                .With(v => v.ContentNumber, episodeNumber)
                .With(v => v.ReleaseDate = new DateTime(2000 + seasonNumber, (episodeNumber % 12) + 1, 5, 0, 0, 0, DateTimeKind.Utc))
                .With(v => v.Monitored = true)
                .Build();

            _episodes.Add(episode);
        }

        private void WithEpisodes()
        {
            WithEpisode(1, 12);
            WithEpisode(1, 13);

            WithEpisode(2, 1);
            WithEpisode(2, 2);
            WithEpisode(2, 3);
            WithEpisode(2, 4);

            WithEpisode(3, 1);
            WithEpisode(3, 2);

            WithEpisode(4, 1);
            WithEpisode(4, 2);
            WithEpisode(4, 3);

            WithEpisode(5, 1);

            WithEpisode(7, 1);
            WithEpisode(7, 2);
        }

        private List<SearchCriteriaBase> WatchForSearchCriteria()
        {
            var result = new List<SearchCriteriaBase>();

            _mockIndexer.Setup(v => v.Fetch(It.IsAny<SingleEpisodeSearchCriteria>()))
                .Callback<SingleEpisodeSearchCriteria>(s => result.Add(s))
                .ReturnsAsync(new List<Parser.Model.ReleaseInfo>());

            _mockIndexer.Setup(v => v.Fetch(It.IsAny<SeasonSearchCriteria>()))
                .Callback<SeasonSearchCriteria>(s => result.Add(s))
                .ReturnsAsync(new List<Parser.Model.ReleaseInfo>());

            return result;
        }

        [Test]
        public async Task Tags_IndexerTags_SeriesNoTags_IndexerNotIncluded()
        {
            _mockIndexer.SetupGet(s => s.Definition).Returns(new IndexerDefinition
            {
                Id = 1,
                Tags = new HashSet<int> { 3 }
            });

            WithEpisodes();

            var allCriteria = WatchForSearchCriteria();

            await Subject.EpisodeSearch(_episodes.First(), true, false);

            var criteria = allCriteria.OfType<SingleEpisodeSearchCriteria>().ToList();

            criteria.Count.Should().Be(0);
        }

        [Test]
        public async Task Tags_IndexerNoTags_SeriesTags_IndexerIncluded()
        {
            _mockIndexer.SetupGet(s => s.Definition).Returns(new IndexerDefinition
            {
                Id = 1
            });

            _series = Builder<Game>.CreateNew()
                .With(v => v.Monitored = true)
                .With(v => v.Tags = new HashSet<int> { 3 })
                .Build();

            Mocker.GetMock<IGameService>()
                .Setup(v => v.GetGame(_series.Id))
                .Returns(_series);

            WithEpisodes();

            var allCriteria = WatchForSearchCriteria();

            await Subject.EpisodeSearch(_episodes.First(), true, false);

            var criteria = allCriteria.OfType<SingleEpisodeSearchCriteria>().ToList();

            criteria.Count.Should().Be(1);
        }

        [Test]
        public async Task Tags_IndexerAndSeriesTagsMatch_IndexerIncluded()
        {
            _mockIndexer.SetupGet(s => s.Definition).Returns(new IndexerDefinition
            {
                Id = 1,
                Tags = new HashSet<int> { 1, 2, 3 }
            });

            _series = Builder<Game>.CreateNew()
                .With(v => v.Monitored = true)
                .With(v => v.Tags = new HashSet<int> { 3, 4, 5 })
                .Build();

            Mocker.GetMock<IGameService>()
                .Setup(v => v.GetGame(_series.Id))
                .Returns(_series);

            WithEpisodes();

            var allCriteria = WatchForSearchCriteria();

            await Subject.EpisodeSearch(_episodes.First(), true, false);

            var criteria = allCriteria.OfType<SingleEpisodeSearchCriteria>().ToList();

            criteria.Count.Should().Be(1);
        }

        [Test]
        public async Task Tags_IndexerAndSeriesTagsMismatch_IndexerNotIncluded()
        {
            _mockIndexer.SetupGet(s => s.Definition).Returns(new IndexerDefinition
            {
                Id = 1,
                Tags = new HashSet<int> { 1, 2, 3 }
            });

            _series = Builder<Game>.CreateNew()
                .With(v => v.Monitored = true)
                .With(v => v.Tags = new HashSet<int> { 4, 5, 6 })
                .Build();

            Mocker.GetMock<IGameService>()
                .Setup(v => v.GetGame(_series.Id))
                .Returns(_series);

            WithEpisodes();

            var allCriteria = WatchForSearchCriteria();

            await Subject.EpisodeSearch(_episodes.First(), true, false);

            var criteria = allCriteria.OfType<SingleEpisodeSearchCriteria>().ToList();

            criteria.Count.Should().Be(0);
        }

        [Test]
        public async Task episodesearch_should_search_by_season_and_episode_number()
        {
            WithEpisodes();

            var allCriteria = WatchForSearchCriteria();

            await Subject.EpisodeSearch(_episodes.First(), true, false);

            var criteria = allCriteria.OfType<SingleEpisodeSearchCriteria>().ToList();

            criteria.Count.Should().Be(1);
            criteria[0].SeasonNumber.Should().Be(1);
            criteria[0].EpisodeNumber.Should().Be(12);
        }

        [Test]
        public async Task episode_search_should_search_by_series_title()
        {
            WithEpisodes();

            var allCriteria = WatchForSearchCriteria();

            await Subject.EpisodeSearch(_episodes.First(), true, false);

            var criteria = allCriteria.OfType<SingleEpisodeSearchCriteria>().ToList();

            criteria.Should().ContainSingle();
            criteria[0].SceneTitles.Should().Equal(_series.Title);
        }

        [Test]
        public async Task seasonsearch_should_search_season()
        {
            WithEpisodes();

            var allCriteria = WatchForSearchCriteria();

            await Subject.SeasonSearch(_series.Id, 2, false, false, true, false);

            var criteria = allCriteria.OfType<SeasonSearchCriteria>().ToList();

            criteria.Count.Should().Be(1);
            criteria[0].SeasonNumber.Should().Be(2);
        }

        [Test]
        public async Task seasonsearch_should_search_single_episode_if_season_has_only_one_episode()
        {
            WithEpisodes();

            var allCriteria = WatchForSearchCriteria();

            await Subject.SeasonSearch(_series.Id, 5, false, false, true, false);

            var seasonCriteria = allCriteria.OfType<SeasonSearchCriteria>().ToList();
            var episodeCriteria = allCriteria.OfType<SingleEpisodeSearchCriteria>().ToList();

            seasonCriteria.Should().BeEmpty();
            episodeCriteria.Count.Should().Be(1);
            episodeCriteria[0].SeasonNumber.Should().Be(5);
            episodeCriteria[0].EpisodeNumber.Should().Be(1);
        }

        [Test]
        public async Task seasonsearch_should_search_platform_zero_like_any_other_port()
        {
            WithEpisode(0, 1);
            WithEpisode(0, 2);

            var allCriteria = WatchForSearchCriteria();

            await Subject.SeasonSearch(_series.Id, 0, false, false, true, false);

            var criteria = allCriteria.OfType<SeasonSearchCriteria>().ToList();

            allCriteria.Should().HaveCount(1);
            criteria.Count.Should().Be(1);
            criteria[0].SeasonNumber.Should().Be(0);
        }

        [Test]
        public async Task seasonsearch_should_skip_search_if_no_episodes_after_filtering()
        {
            WithEpisodes();
            _episodes.ForEach(e => e.EpisodeFileId = 1);

            var allCriteria = WatchForSearchCriteria();

            await Subject.SeasonSearch(_series.Id, 1, true, false, true, false);

            var criteria = allCriteria.OfType<SeasonSearchCriteria>().ToList();

            criteria.Count.Should().Be(0);
        }
    }
}
