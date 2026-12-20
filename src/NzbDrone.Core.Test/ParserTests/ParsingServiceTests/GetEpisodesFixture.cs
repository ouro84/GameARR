using System;
using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.ParserTests.ParsingServiceTests
{
    [TestFixture]
    public class GetEpisodesFixture : TestBase<ParsingService>
    {
        private Game _series;
        private List<Content> _episodes;
        private ParsedEpisodeInfo _parsedEpisodeInfo;
        private SingleEpisodeSearchCriteria _singleEpisodeSearchCriteria;

        [SetUp]
        public void Setup()
        {
            _series = Builder<Game>.CreateNew()
                .With(s => s.Title = "30 Stone")
                .With(s => s.CleanTitle = "stone")
                .Build();

            _episodes = Builder<Content>.CreateListOfSize(1)
                                        .All()
                                        .Build()
                                        .ToList();

            _parsedEpisodeInfo = new ParsedEpisodeInfo
            {
                SeriesTitle = _series.Title,
                SeasonNumbers = [1],
                EpisodeNumbers = [1],
                Languages = [Language.English]
            };

            _singleEpisodeSearchCriteria = new SingleEpisodeSearchCriteria
            {
                Series = _series,
                EpisodeNumber = _episodes.First().ContentNumber,
                SeasonNumber = _episodes.First().PlatformId,
                Episodes = _episodes
            };

            Mocker.GetMock<IGameService>()
                  .Setup(s => s.FindAllByTitle(It.IsAny<string>()))
                  .Returns(new List<Game> { _series });

            Mocker.GetMock<IContentService>()
                  .Setup(s => s.GetContentByGame(It.IsAny<int>()))
                  .Returns(new List<Content>());
        }

        private void GivenFullSeason()
        {
            _parsedEpisodeInfo.FullSeason = true;
            _parsedEpisodeInfo.EpisodeNumbers = Array.Empty<int>();
        }

        private void GivenSeriesEpisodes(params List<Content>[] episodes)
        {
            Mocker.GetMock<IContentService>()
                  .Setup(s => s.GetContentByGame(_series.Id))
                  .Returns(episodes.SelectMany(e => e).ToList());
        }

        private List<Content> GivenSeasonEpisodes(int seasonNumber, int count)
        {
            return Builder<Content>.CreateListOfSize(count)
                                   .All()
                                   .With(e => e.PlatformId = seasonNumber)
                                   .TheFirst(count)
                                   .With((e, i) => e.Id = (seasonNumber * 100) + i)
                                   .Build()
                                   .ToList();
        }

        [Test]
        public void should_find_episode()
        {
            Subject.Map(_parsedEpisodeInfo, _series.TvdbId, _series.TvRageId, _series.ImdbId, _series.TmdbId);

            Mocker.GetMock<IContentService>()
                .Verify(v => v.FindContent(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int>()), Times.Once());
        }

        [Test]
        public void should_match_episode_with_search_criteria()
        {
            Subject.Map(_parsedEpisodeInfo, _series.TvdbId, _series.TvRageId, _series.ImdbId, _series.TmdbId, _singleEpisodeSearchCriteria);

            Mocker.GetMock<IContentService>()
                .Verify(v => v.FindContent(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int>()), Times.Never());
        }

        [Test]
        public void should_fallback_to_findEpisode_when_search_criteria_match_fails()
        {
            _episodes.First().ContentNumber = 10;

            Subject.Map(_parsedEpisodeInfo, _series.TvdbId, _series.TvRageId, _series.ImdbId, _series.TmdbId, _singleEpisodeSearchCriteria);

            Mocker.GetMock<IContentService>()
                .Verify(v => v.FindContent(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int>()), Times.Once());
        }

        [Test]
        public void should_not_use_tvdb_season_when_not_a_scene_source()
        {
            const int tvdbSeasonNumber = 5;

            Subject.GetEpisodes(_parsedEpisodeInfo, _series, false, null);

            Mocker.GetMock<IContentService>()
                .Verify(v => v.FindContent(_series.Id, tvdbSeasonNumber, _parsedEpisodeInfo.EpisodeNumbers.First()), Times.Never());

            Mocker.GetMock<IContentService>()
                .Verify(v => v.FindContent(_series.Id, _parsedEpisodeInfo.SeasonNumbers.First(), _parsedEpisodeInfo.EpisodeNumbers.First()), Times.Once());
        }

        [Test]
        public void should_lookup_full_season_by_season_number()
        {
            GivenFullSeason();

            Mocker.GetMock<IContentService>()
                .Setup(s => s.GetContentsByPort(_series.Id, _parsedEpisodeInfo.SeasonNumbers.First()))
                .Returns(_episodes);

            Subject.GetEpisodes(_parsedEpisodeInfo, _series, true, null);

            Mocker.GetMock<IContentService>()
                .Verify(v => v.GetContentsByPort(It.IsAny<int>(), It.IsAny<int>()), Times.Once);
        }

        [Test]
        public void should_lookup_every_season_in_a_multi_season_pack()
        {
            GivenFullSeason();
            _parsedEpisodeInfo.SeasonNumbers = [1, 2, 3];

            GivenSeriesEpisodes(GivenSeasonEpisodes(1, 2), GivenSeasonEpisodes(2, 3), GivenSeasonEpisodes(3, 1), GivenSeasonEpisodes(4, 2));

            var result = Subject.GetEpisodes(_parsedEpisodeInfo, _series, true, null);

            result.Select(e => e.PlatformId).Should().Equal(1, 1, 2, 2, 2, 3);

            Mocker.GetMock<IContentService>()
                .Verify(v => v.GetContentByGame(_series.Id), Times.Once);

            Mocker.GetMock<IContentService>()
                .Verify(v => v.GetContentsByPort(It.IsAny<int>(), It.IsAny<int>()), Times.Never);
        }

        [Test]
        public void should_skip_seasons_missing_from_the_series_in_a_multi_season_pack()
        {
            GivenFullSeason();
            _parsedEpisodeInfo.SeasonNumbers = [1, 2];

            GivenSeriesEpisodes(GivenSeasonEpisodes(1, 2));

            var result = Subject.GetEpisodes(_parsedEpisodeInfo, _series, true, null);

            result.Should().HaveCount(2);
        }

        [Test]
        public void should_return_episodes_of_every_season_of_a_multi_season_pack_if_not_scene_source()
        {
            GivenFullSeason();
            _parsedEpisodeInfo.SeasonNumbers = [1, 2];

            GivenSeriesEpisodes(GivenSeasonEpisodes(1, 2), GivenSeasonEpisodes(2, 2));

            var result = Subject.GetEpisodes(_parsedEpisodeInfo, _series, false, null);

            result.Select(e => e.PlatformId).Should().Equal(1, 1, 2, 2);
        }

        [Test]
        public void should_use_season_zero_when_looking_up_is_partial_special_episode_found_by_title()
        {
            _parsedEpisodeInfo.SeasonNumbers = [1];
            _parsedEpisodeInfo.EpisodeNumbers = new int[] { 0 };
            _parsedEpisodeInfo.ReleaseTitle = "Series.Title.S01E00.My.Special.Episode.1080p.AMZN.WEB-DL.DDP5.1.H264-TEPES";

            Mocker.GetMock<IContentService>()
                  .Setup(s => s.FindContentByTitle(_series.TvdbId, 0, _parsedEpisodeInfo.ReleaseTitle))
                  .Returns(
                      Builder<Content>.CreateNew()
                                      .With(e => e.PlatformId = 0)
                                      .With(e => e.ContentNumber = 1)
                                      .Build());

            Subject.Map(_parsedEpisodeInfo, _series.TvdbId, _series.TvRageId, _series.ImdbId, _series.TmdbId);

            Mocker.GetMock<IContentService>()
                  .Verify(v => v.FindContent(_series.TvdbId, 0, 1), Times.Once());
        }

        [Test]
        public void should_use_original_parse_result_when_special_episode_lookup_by_title_fails()
        {
            _parsedEpisodeInfo.SeasonNumbers = [1];
            _parsedEpisodeInfo.EpisodeNumbers = new int[] { 0 };
            _parsedEpisodeInfo.ReleaseTitle = "Series.Title.S01E00.My.Special.Episode.1080p.AMZN.WEB-DL.DDP5.1.H264-TEPES";

            Mocker.GetMock<IContentService>()
                  .Setup(s => s.FindContentByTitle(_series.TvdbId, 0, _parsedEpisodeInfo.ReleaseTitle))
                  .Returns((Content)null);

            Subject.Map(_parsedEpisodeInfo, _series.TvdbId, _series.TvRageId, _series.ImdbId, _series.TmdbId);

            Mocker.GetMock<IContentService>()
                  .Verify(v => v.FindContent(_series.TvdbId, _parsedEpisodeInfo.SeasonNumbers.First(), _parsedEpisodeInfo.EpisodeNumbers.First()), Times.Once());
        }
    }
}
