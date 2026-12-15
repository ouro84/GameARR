using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Extensions;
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
        private Series _series;
        private List<Episode> _episodes;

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

            _series = Builder<Series>.CreateNew()
                .With(v => v.Monitored = true)
                .Build();

            _episodes = new List<Episode>();

            Mocker.GetMock<ISeriesService>()
                .Setup(v => v.GetSeries(_series.Id))
                .Returns(_series);

            Mocker.GetMock<IEpisodeService>()
                .Setup(v => v.GetEpisodesBySeason(_series.Id, It.IsAny<int>()))
                .Returns<int, int>((i, j) => _episodes.Where(d => d.SeasonNumber == j).ToList());
        }

        private void WithEpisode(int seasonNumber, int episodeNumber, string airDate = null)
        {
            var episode = Builder<Episode>.CreateNew()
                .With(v => v.SeriesId == _series.Id)
                .With(v => v.Series == _series)
                .With(v => v.SeasonNumber, seasonNumber)
                .With(v => v.EpisodeNumber, episodeNumber)
                .With(v => v.AirDate = airDate ?? $"{2000 + seasonNumber}-{(episodeNumber % 12) + 1:00}-05")
                .With(v => v.AirDateUtc = DateTime.ParseExact(v.AirDate, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal).ToUniversalTime())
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

            _mockIndexer.Setup(v => v.Fetch(It.IsAny<DailyEpisodeSearchCriteria>()))
                .Callback<DailyEpisodeSearchCriteria>(s => result.Add(s))
                .ReturnsAsync(new List<Parser.Model.ReleaseInfo>());

            _mockIndexer.Setup(v => v.Fetch(It.IsAny<DailySeasonSearchCriteria>()))
                .Callback<DailySeasonSearchCriteria>(s => result.Add(s))
                .ReturnsAsync(new List<Parser.Model.ReleaseInfo>());

            _mockIndexer.Setup(v => v.Fetch(It.IsAny<AnimeEpisodeSearchCriteria>()))
                .Callback<AnimeEpisodeSearchCriteria>(s => result.Add(s))
                .ReturnsAsync(new List<Parser.Model.ReleaseInfo>());

            _mockIndexer.Setup(v => v.Fetch(It.IsAny<AnimeSeasonSearchCriteria>()))
                .Callback<AnimeSeasonSearchCriteria>(s => result.Add(s))
                .ReturnsAsync(new List<Parser.Model.ReleaseInfo>());

            _mockIndexer.Setup(v => v.Fetch(It.IsAny<SpecialEpisodeSearchCriteria>()))
                .Callback<SpecialEpisodeSearchCriteria>(s => result.Add(s))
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

            _series = Builder<Series>.CreateNew()
                .With(v => v.Monitored = true)
                .With(v => v.Tags = new HashSet<int> { 3 })
                .Build();

            Mocker.GetMock<ISeriesService>()
                .Setup(v => v.GetSeries(_series.Id))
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

            _series = Builder<Series>.CreateNew()
                .With(v => v.Monitored = true)
                .With(v => v.Tags = new HashSet<int> { 3, 4, 5 })
                .Build();

            Mocker.GetMock<ISeriesService>()
                .Setup(v => v.GetSeries(_series.Id))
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

            _series = Builder<Series>.CreateNew()
                .With(v => v.Monitored = true)
                .With(v => v.Tags = new HashSet<int> { 4, 5, 6 })
                .Build();

            Mocker.GetMock<ISeriesService>()
                .Setup(v => v.GetSeries(_series.Id))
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
        public async Task seasonsearch_should_skip_search_if_no_episodes_after_filtering()
        {
            WithEpisodes();
            _episodes.ForEach(e => e.EpisodeFileId = 1);

            var allCriteria = WatchForSearchCriteria();

            await Subject.SeasonSearch(_series.Id, 1, true, false, true, false);

            var criteria = allCriteria.OfType<SeasonSearchCriteria>().ToList();

            criteria.Count.Should().Be(0);
        }

        [Test]
        public async Task season_search_for_anime_completed_season_should_search_packs_only()
        {
            WithEpisodes();
            _series.SeriesType = SeriesTypes.Anime;
            _episodes.ForEach(e => e.EpisodeFileId = 0);

            var allCriteria = WatchForSearchCriteria();

            await Subject.SeasonSearch(_series.Id, 1, false, false, true, false);

            allCriteria.OfType<AnimeSeasonSearchCriteria>().Should().NotBeEmpty();
            allCriteria.OfType<AnimeEpisodeSearchCriteria>().Should().BeEmpty();
        }

        [Test]
        public async Task season_search_for_anime_should_not_search_episodes_when_final_episode_airs_within_24_hours()
        {
            WithEpisodes();
            _series.SeriesType = SeriesTypes.Anime;
            _episodes.ForEach(e => e.EpisodeFileId = 0);

            var season1 = _episodes.Where(e => e.SeasonNumber == 1).OrderBy(e => e.EpisodeNumber).ToList();
            season1[season1.Count - 1].AirDateUtc = DateTime.UtcNow.AddHours(6);

            var allCriteria = WatchForSearchCriteria();

            await Subject.SeasonSearch(_series.Id, 1, false, false, true, false);

            allCriteria.OfType<AnimeSeasonSearchCriteria>().Should().NotBeEmpty();
            allCriteria.OfType<AnimeEpisodeSearchCriteria>().Should().BeEmpty();
        }

        [Test]
        public async Task season_search_for_anime_should_use_full_season_to_judge_completed_when_searching_a_subset()
        {
            WithEpisodes();
            _series.SeriesType = SeriesTypes.Anime;
            _episodes.ForEach(e => e.EpisodeFileId = 0);

            var season1 = _episodes.Where(e => e.SeasonNumber == 1).OrderBy(e => e.EpisodeNumber).ToList();
            season1[season1.Count - 1].AirDateUtc = DateTime.UtcNow.AddDays(5);
            var subset = season1.Where(e => e.AirDateUtc.Value.Before(DateTime.UtcNow)).ToList();

            var allCriteria = WatchForSearchCriteria();

            await Subject.SeasonSearch(_series.Id, 1, subset, false, true, false);

            allCriteria.OfType<AnimeEpisodeSearchCriteria>().Should().NotBeEmpty();
        }

        [Test]
        public async Task season_search_for_anime_airing_season_should_search_aired_episodes()
        {
            WithEpisodes();
            _series.SeriesType = SeriesTypes.Anime;
            _episodes.ForEach(e => e.EpisodeFileId = 0);

            var season1 = _episodes.Where(e => e.SeasonNumber == 1).OrderBy(e => e.EpisodeNumber).ToList();
            season1[0].AirDateUtc = DateTime.UtcNow.AddDays(-1);
            season1[1].AirDateUtc = DateTime.UtcNow.AddDays(5);

            var allCriteria = WatchForSearchCriteria();

            await Subject.SeasonSearch(_series.Id, 1, false, false, true, false);

            var episodeCriteria = allCriteria.OfType<AnimeEpisodeSearchCriteria>().ToList();
            episodeCriteria.Should().HaveCount(1);
            episodeCriteria.ForEach(c => c.IsSeasonSearch.Should().BeTrue());
        }

        [Test]
        public async Task season_search_for_anime_airing_should_search_for_each_monitored_aired_episode()
        {
            WithEpisodes();
            _series.SeriesType = SeriesTypes.Anime;
            _episodes.ForEach(e => e.EpisodeFileId = 0);

            var season1 = _episodes.Where(e => e.SeasonNumber == 1).OrderBy(e => e.EpisodeNumber).ToList();
            season1[0].AirDateUtc = DateTime.UtcNow.AddDays(-1);
            season1[season1.Count - 1].AirDateUtc = DateTime.UtcNow.AddDays(5);

            var allCriteria = WatchForSearchCriteria();

            await Subject.SeasonSearch(_series.Id, 1, true, false, true, false);

            var criteria = allCriteria.OfType<AnimeEpisodeSearchCriteria>().ToList();

            criteria.Count.Should().Be(season1.Count(e => e.AirDateUtc.Value.Before(DateTime.UtcNow)));
        }

        [Test]
        public async Task season_search_for_anime_airing_should_not_search_for_unmonitored_episodes()
        {
            WithEpisodes();
            _series.SeriesType = SeriesTypes.Anime;
            _episodes.ForEach(e => e.Monitored = false);
            _episodes.ForEach(e => e.EpisodeFileId = 0);

            var season1 = _episodes.Where(e => e.SeasonNumber == 1).OrderBy(e => e.EpisodeNumber).ToList();
            season1[0].AirDateUtc = DateTime.UtcNow.AddDays(-1);
            season1[season1.Count - 1].AirDateUtc = DateTime.UtcNow.AddDays(5);

            var allCriteria = WatchForSearchCriteria();

            await Subject.SeasonSearch(_series.Id, 1, false, true, true, false);

            var criteria = allCriteria.OfType<AnimeEpisodeSearchCriteria>().ToList();

            criteria.Count.Should().Be(0);
        }

        [Test]
        public async Task season_search_for_anime_should_not_search_for_unaired_episodes()
        {
            WithEpisodes();
            _series.SeriesType = SeriesTypes.Anime;
            _episodes.ForEach(e => e.AirDateUtc = DateTime.UtcNow.AddDays(5));
            _episodes.ForEach(e => e.EpisodeFileId = 0);

            var seasonNumber = 1;
            var allCriteria = WatchForSearchCriteria();

            await Subject.SeasonSearch(_series.Id, seasonNumber, false, false, true, false);

            var criteria = allCriteria.OfType<AnimeEpisodeSearchCriteria>().ToList();

            criteria.Count.Should().Be(0);
        }

        [Test]
        public async Task season_search_for_anime_should_not_search_for_episodes_with_files()
        {
            WithEpisodes();
            _series.SeriesType = SeriesTypes.Anime;
            _episodes.ForEach(e => e.EpisodeFileId = 1);

            var seasonNumber = 1;
            var allCriteria = WatchForSearchCriteria();

            await Subject.SeasonSearch(_series.Id, seasonNumber, true, false, true, false);

            var criteria = allCriteria.OfType<AnimeEpisodeSearchCriteria>().ToList();

            criteria.Count.Should().Be(0);
        }

        [Test]
        public async Task season_search_for_anime_airing_should_set_isSeasonSearch_flag()
        {
            WithEpisodes();
            _series.SeriesType = SeriesTypes.Anime;
            _episodes.ForEach(e => e.EpisodeFileId = 0);

            var season1 = _episodes.Where(e => e.SeasonNumber == 1).OrderBy(e => e.EpisodeNumber).ToList();
            season1[0].AirDateUtc = DateTime.UtcNow.AddDays(-1);
            season1[season1.Count - 1].AirDateUtc = DateTime.UtcNow.AddDays(5);

            var allCriteria = WatchForSearchCriteria();

            await Subject.SeasonSearch(_series.Id, 1, true, false, true, false);

            var criteria = allCriteria.OfType<AnimeEpisodeSearchCriteria>().ToList();

            criteria.Should().NotBeEmpty();
            criteria.ForEach(c => c.IsSeasonSearch.Should().BeTrue());
        }

        [Test]
        public async Task season_search_for_anime_should_search_for_each_monitored_season()
        {
            WithEpisodes();
            _series.SeriesType = SeriesTypes.Anime;
            _episodes.ForEach(e => e.EpisodeFileId = 0);

            var seasonNumber = 1;
            var allCriteria = WatchForSearchCriteria();

            await Subject.SeasonSearch(_series.Id, seasonNumber, true, false, true, false);

            var criteria = allCriteria.OfType<AnimeSeasonSearchCriteria>().ToList();

            var episodesForSeason1 = _episodes.Where(e => e.SeasonNumber == seasonNumber);
            criteria.Count.Should().Be(episodesForSeason1.Select(e => e.SeasonNumber).Distinct().Count());
        }

        [Test]
        public async Task season_search_for_anime_should_not_search_for_unmonitored_season()
        {
            WithEpisodes();
            _series.SeriesType = SeriesTypes.Anime;
            _episodes.ForEach(e => e.Monitored = false);
            _episodes.ForEach(e => e.EpisodeFileId = 0);

            var seasonNumber = 1;
            var allCriteria = WatchForSearchCriteria();

            await Subject.SeasonSearch(_series.Id, seasonNumber, false, true, true, false);

            var criteria = allCriteria.OfType<AnimeSeasonSearchCriteria>().ToList();

            criteria.Count.Should().Be(0);
        }

        [Test]
        public async Task season_search_for_anime_should_not_search_for_unaired_season()
        {
            WithEpisodes();
            _series.SeriesType = SeriesTypes.Anime;
            _episodes.ForEach(e => e.AirDateUtc = DateTime.UtcNow.AddDays(5));
            _episodes.ForEach(e => e.EpisodeFileId = 0);

            var seasonNumber = 1;
            var allCriteria = WatchForSearchCriteria();

            await Subject.SeasonSearch(_series.Id, seasonNumber, false, false, true, false);

            var criteria = allCriteria.OfType<AnimeSeasonSearchCriteria>().ToList();

            criteria.Count.Should().Be(0);
        }

        [Test]
        public async Task season_search_for_anime_should_not_search_for_season_with_files()
        {
            WithEpisodes();
            _series.SeriesType = SeriesTypes.Anime;
            _episodes.ForEach(e => e.EpisodeFileId = 1);

            var seasonNumber = 1;
            var allCriteria = WatchForSearchCriteria();

            await Subject.SeasonSearch(_series.Id, seasonNumber, true, false, true, false);

            var criteria = allCriteria.OfType<AnimeSeasonSearchCriteria>().ToList();

            criteria.Count.Should().Be(0);
        }

        [Test]
        public async Task season_search_for_daily_should_search_multiple_years()
        {
            WithEpisode(1, 1, "2005-12-30");
            WithEpisode(1, 2, "2005-12-31");
            WithEpisode(1, 3, "2006-01-01");
            WithEpisode(1, 4, "2006-01-02");
            _series.SeriesType = SeriesTypes.Daily;

            var allCriteria = WatchForSearchCriteria();

            await Subject.SeasonSearch(_series.Id, 1, false, false, true, false);

            var criteria = allCriteria.OfType<DailySeasonSearchCriteria>().ToList();

            criteria.Count.Should().Be(2);
            criteria[0].Year.Should().Be(2005);
            criteria[1].Year.Should().Be(2006);
        }

        [Test]
        public async Task season_search_for_daily_should_search_single_episode_if_possible()
        {
            WithEpisode(1, 1, "2005-12-30");
            WithEpisode(1, 2, "2005-12-31");
            WithEpisode(1, 3, "2006-01-01");
            _series.SeriesType = SeriesTypes.Daily;

            var allCriteria = WatchForSearchCriteria();

            await Subject.SeasonSearch(_series.Id, 1, false, false, true, false);

            var criteria1 = allCriteria.OfType<DailySeasonSearchCriteria>().ToList();
            var criteria2 = allCriteria.OfType<DailyEpisodeSearchCriteria>().ToList();

            criteria1.Count.Should().Be(1);
            criteria1[0].Year.Should().Be(2005);

            criteria2.Count.Should().Be(1);
            criteria2[0].AirDate.Should().Be(new DateTime(2006, 1, 1));
        }

        [Test]
        public async Task season_search_for_daily_should_not_search_for_unmonitored_episodes()
        {
            WithEpisode(1, 1, "2005-12-30");
            WithEpisode(1, 2, "2005-12-31");
            WithEpisode(1, 3, "2006-01-01");
            _series.SeriesType = SeriesTypes.Daily;
            _episodes[0].Monitored = false;

            var allCriteria = WatchForSearchCriteria();

            await Subject.SeasonSearch(_series.Id, 1, false, true, true, false);

            var criteria1 = allCriteria.OfType<DailySeasonSearchCriteria>().ToList();
            var criteria2 = allCriteria.OfType<DailyEpisodeSearchCriteria>().ToList();

            criteria1.Should().HaveCount(0);
            criteria2.Should().HaveCount(2);
        }
    }
}
