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
    public class MapFixture : TestBase<ParsingService>
    {
        private Game _game;
        private List<Content> _contents;
        private ParsedContentInfo _parsedContentInfo;
        private SingleEpisodeSearchCriteria _singleContentSearchCriteria;

        [SetUp]
        public void Setup()
        {
            _game = Builder<Game>.CreateNew()
                .With(s => s.Title = "30 Stone")
                .With(s => s.CleanTitle = "stone")
                .Build();

            _contents = Builder<Content>.CreateListOfSize(1)
                                        .All()
                                        .Build()
                                        .ToList();

            _parsedContentInfo = new ParsedContentInfo
            {
                GameTitle = _game.Title,
                GameTitleInfo = new GameTitleInfo(),
                PlatformIds = [1],
                ContentNumbers = [1],
                Languages = [Language.English]
            };

            _singleContentSearchCriteria = new SingleEpisodeSearchCriteria
            {
                Series = _game,
                EpisodeNumber = _contents.First().ContentNumber,
                SeasonNumber = _contents.First().PlatformId,
                Episodes = _contents
            };

            Mocker.GetMock<IContentService>()
                  .Setup(s => s.GetContentByGame(It.IsAny<int>()))
                  .Returns(new List<Content>());

            Mocker.GetMock<IGameService>()
                  .Setup(s => s.FindByTvRageId(It.IsAny<int>()))
                  .Returns(new List<Game>());

            Mocker.GetMock<IGameService>()
                  .Setup(s => s.FindByImdbId(It.IsAny<string>()))
                  .Returns(new List<Game>());

            Mocker.GetMock<IGameService>()
                  .Setup(s => s.FindByTmdbId(It.IsAny<int>()))
                  .Returns(new List<Game>());

            Mocker.GetMock<IGameService>()
                  .Setup(s => s.FindAllByTitle(It.IsAny<string>()))
                  .Returns(new List<Game>());

            Mocker.GetMock<IGameService>()
                  .Setup(s => s.FindAllByTitle(It.IsAny<string>(), It.IsAny<int>()))
                  .Returns(new List<Game>());
        }

        private void GivenMatchByGameTitle()
        {
            Mocker.GetMock<IGameService>()
                  .Setup(s => s.FindAllByTitle(It.IsAny<string>()))
                  .Returns(new List<Game> { _game });
        }

        private void GivenMatchByTvdbId()
        {
            Mocker.GetMock<IGameService>()
                  .Setup(s => s.FindByTvdbId(It.IsAny<int>()))
                  .Returns(_game);
        }

        private void GivenMatchByTvRageId()
        {
            Mocker.GetMock<IGameService>()
                  .Setup(s => s.FindByTvRageId(It.IsAny<int>()))
                  .Returns(new List<Game> { _game });
        }

        private void GivenParseResultGameDoesntMatchSearchCriteria()
        {
            _parsedContentInfo.GameTitle = "Another Name";
        }

        [Test]
        public void should_lookup_game_by_name()
        {
            GivenMatchByGameTitle();

            Subject.Map(_parsedContentInfo, _game.TvdbId, _game.TvRageId, _game.ImdbId, _game.TmdbId);

            Mocker.GetMock<IGameService>()
                  .Verify(v => v.FindAllByTitle(It.IsAny<string>()), Times.Once());
        }

        [Test]
        public void should_use_tvdbid_when_game_title_lookup_fails()
        {
            GivenMatchByTvdbId();

            Subject.Map(_parsedContentInfo, _game.TvdbId, _game.TvRageId, _game.ImdbId, _game.TmdbId);

            Mocker.GetMock<IGameService>()
                  .Verify(v => v.FindByTvdbId(It.IsAny<int>()), Times.Once());
        }

        [Test]
        public void should_use_tvrageid_when_game_title_lookup_fails()
        {
            GivenMatchByTvRageId();

            Subject.Map(_parsedContentInfo, 0, _game.TvRageId, null, 0);

            Mocker.GetMock<IGameService>()
                  .Verify(v => v.FindByTvRageId(It.IsAny<int>()), Times.Once());
        }

        [Test]
        public void should_use_search_criteria_game_title()
        {
            GivenMatchByGameTitle();

            Subject.Map(_parsedContentInfo, _game.TvdbId, _game.TvRageId, _game.ImdbId, _game.TmdbId, _singleContentSearchCriteria);

            Mocker.GetMock<IGameService>()
                  .Verify(v => v.FindAllByTitle(It.IsAny<string>()), Times.Never());
        }

        [Test]
        public void should_FindByTitle_when_search_criteria_matching_fails()
        {
            GivenParseResultGameDoesntMatchSearchCriteria();

            Subject.Map(_parsedContentInfo, 10, 10, null, 0, _singleContentSearchCriteria);

            Mocker.GetMock<IGameService>()
                  .Verify(v => v.FindAllByTitle(It.IsAny<string>()), Times.Once());
        }

        [Test]
        public void should_FindByTitle_using_year_when_FindByTitle_matching_fails()
        {
            GivenParseResultGameDoesntMatchSearchCriteria();

            _parsedContentInfo.GameTitleInfo = new GameTitleInfo
            {
                Title = "Series Title 2017",
                TitleWithoutYear = "Series Title",
                Year = 2017
            };

            Mocker.GetMock<IGameService>()
                  .Setup(s => s.FindAllByTitle(_parsedContentInfo.GameTitleInfo.TitleWithoutYear, _parsedContentInfo.GameTitleInfo.Year))
                  .Returns(new List<Game> { _game });

            Subject.Map(_parsedContentInfo, 10, 10, null, 0, _singleContentSearchCriteria);

            Mocker.GetMock<IGameService>()
                  .Verify(v => v.FindAllByTitle(It.IsAny<string>(), It.IsAny<int>()), Times.Once());
        }

        [Test]
        public void should_FindByTvdbId_when_search_criteria_and_FindByTitle_matching_fails()
        {
            GivenParseResultGameDoesntMatchSearchCriteria();

            Subject.Map(_parsedContentInfo, 10, 10, null, 0, _singleContentSearchCriteria);

            Mocker.GetMock<IGameService>()
                  .Verify(v => v.FindByTvdbId(It.IsAny<int>()), Times.Once());
        }

        [Test]
        public void should_FindByTvRageId_when_search_criteria_and_FindByTitle_matching_fails()
        {
            GivenParseResultGameDoesntMatchSearchCriteria();

            Subject.Map(_parsedContentInfo, 0, 10, null, 0, _singleContentSearchCriteria);

            Mocker.GetMock<IGameService>()
                  .Verify(v => v.FindByTvRageId(It.IsAny<int>()), Times.Once());
        }

        [Test]
        public void should_not_FindByTvRageId_when_search_criteria_and_FindByTitle_matching_fails_and_tvdb_id_is_specified()
        {
            GivenParseResultGameDoesntMatchSearchCriteria();

            Subject.Map(_parsedContentInfo, 10, 10, null, 0, _singleContentSearchCriteria);

            Mocker.GetMock<IGameService>()
                .Verify(v => v.FindByTvRageId(It.IsAny<int>()), Times.Never());
        }

        [Test]
        public void should_FindByImdbId_when_search_criteria_and_FindByTitle_matching_fails()
        {
            GivenParseResultGameDoesntMatchSearchCriteria();

            Subject.Map(_parsedContentInfo, 0, 0, "tt12345", 0, _singleContentSearchCriteria);

            Mocker.GetMock<IGameService>()
                .Verify(v => v.FindByImdbId(It.IsAny<string>()), Times.Once());
        }

        [Test]
        public void should_not_FindByImdbId_when_search_criteria_and_FindByTitle_matching_fails_and_tvdb_id_is_specified()
        {
            GivenParseResultGameDoesntMatchSearchCriteria();

            Subject.Map(_parsedContentInfo, 10, 10, "tt12345", 0, _singleContentSearchCriteria);

            Mocker.GetMock<IGameService>()
                .Verify(v => v.FindByImdbId(It.IsAny<string>()), Times.Never());
        }

        [Test]
        public void should_FindByTmdbId_when_search_criteria_and_FindByTitle_matching_fails()
        {
            GivenParseResultGameDoesntMatchSearchCriteria();

            Subject.Map(_parsedContentInfo, 0, 0, null, 12345, _singleContentSearchCriteria);

            Mocker.GetMock<IGameService>()
                .Verify(v => v.FindByTmdbId(12345), Times.Once());
        }

        [Test]
        public void should_not_FindByTmdbId_when_tvdb_id_is_specified()
        {
            GivenParseResultGameDoesntMatchSearchCriteria();

            Subject.Map(_parsedContentInfo, 10, 0, null, 12345, _singleContentSearchCriteria);

            Mocker.GetMock<IGameService>()
                .Verify(v => v.FindByTmdbId(It.IsAny<int>()), Times.Never());
        }

        [Test]
        public void should_match_search_criteria_game_by_tmdb_id()
        {
            GivenParseResultGameDoesntMatchSearchCriteria();

            _singleContentSearchCriteria.Series.TmdbId = 12345;

            var result = Subject.Map(_parsedContentInfo, 0, 0, null, 12345, _singleContentSearchCriteria);

            result.Game.Should().Be(_singleContentSearchCriteria.Series);
            result.GameMatchType.Should().Be(GameMatchType.Id);
        }

        [Test]
        public void should_find_game_by_tmdb_id_when_title_does_not_match()
        {
            Mocker.GetMock<IGameService>()
                  .Setup(s => s.FindByTmdbId(12345))
                  .Returns(new List<Game> { _game });

            var result = Subject.Map(_parsedContentInfo, 0, 0, null, 12345);

            result.Game.Should().Be(_game);
            result.GameMatchType.Should().Be(GameMatchType.Id);
        }

        [Test]
        public void should_report_ambiguous_games_when_multiple_games_share_a_tmdb_id_and_title_does_not_match()
        {
            var game = Builder<Game>.CreateNew()
                                        .With(s => s.Id = 2)
                                        .With(s => s.CleanTitle = "seriesa")
                                        .Build();

            var otherGame = Builder<Game>.CreateNew()
                                             .With(s => s.Id = 3)
                                             .With(s => s.CleanTitle = "seriesb")
                                             .Build();

            Mocker.GetMock<IGameService>()
                  .Setup(s => s.FindByTmdbId(12345))
                  .Returns(new List<Game> { game, otherGame });

            var result = Subject.Map(_parsedContentInfo, 0, 0, null, 12345);

            result.Game.Should().BeNull();
            result.AmbiguousGames.Should().BeEquivalentTo(new[] { game, otherGame });
        }

        [Test]
        public void should_use_tvrageid_match_from_search_criteria_when_title_match_fails()
        {
            GivenParseResultGameDoesntMatchSearchCriteria();

            Subject.Map(_parsedContentInfo, _game.TvdbId, _game.TvRageId, _game.ImdbId, _game.TmdbId, _singleContentSearchCriteria);

            Mocker.GetMock<IGameService>()
                  .Verify(v => v.FindAllByTitle(It.IsAny<string>()), Times.Never());
        }

        [Test]
        public void should_use_year_when_looking_up_by_all_titles_in_release_title()
        {
            var alias = "Series Alias";
            var title = "Series Title";

            _parsedContentInfo.GameTitle = $"Series Title AKA Series Alias {_game.Year}";
            _parsedContentInfo.GameTitleInfo.AllTitles = [
                title,
                alias
            ];
            _parsedContentInfo.GameTitleInfo.Year = _game.Year;

            Mocker.GetMock<IGameService>()
                .Setup(s => s.FindAllByTitle(title, _game.Year))
                .Returns(new List<Game> { _game });

            var result = Subject.Map(_parsedContentInfo, 0, 0, "", 0, null);

            result.Game.Should().Be(_game);
        }

        [Test]
        public void should_use_title_with_year_when_looking_up_by_all_titles_in_release_title()
        {
            var alias = "Series Alias";
            var title = "Series Title";

            _parsedContentInfo.GameTitle = $"Series Title AKA Series Alias {_game.Year}";
            _parsedContentInfo.GameTitleInfo.AllTitles = [
                title,
                alias
            ];
            _parsedContentInfo.GameTitleInfo.Year = _game.Year;

            Mocker.GetMock<IGameService>()
                .Setup(s => s.FindAllByTitle($"{title} {_game.Year}"))
                .Returns(new List<Game> { _game });

            var result = Subject.Map(_parsedContentInfo, 0, 0, "", 0, null);

            result.Game.Should().Be(_game);
        }

        [Test]
        public void should_report_ambiguous_games_when_title_matches_multiple_games()
        {
            var otherGame = Builder<Game>.CreateNew()
                                             .With(s => s.Id = 2)
                                             .Build();

            Mocker.GetMock<IGameService>()
                  .Setup(s => s.FindAllByTitle(It.IsAny<string>()))
                  .Returns(new List<Game> { _game, otherGame });

            var result = Subject.Map(_parsedContentInfo, 0, 0, null, 0);

            result.Game.Should().BeNull();
            result.AmbiguousGames.Should().BeEquivalentTo(new[] { _game, otherGame });
        }

        [Test]
        public void should_match_by_id_when_title_matches_multiple_games()
        {
            var otherGame = Builder<Game>.CreateNew()
                                             .With(s => s.Id = 2)
                                             .Build();

            _game.TvdbId = 81189;

            Mocker.GetMock<IGameService>()
                  .Setup(s => s.FindAllByTitle(It.IsAny<string>()))
                  .Returns(new List<Game> { _game, otherGame });

            Mocker.GetMock<IGameService>()
                  .Setup(s => s.FindByTvdbId(81189))
                  .Returns(_game);

            var result = Subject.Map(_parsedContentInfo, 81189, 0, null, 0);

            result.Game.Should().Be(_game);
            result.GameMatchType.Should().Be(GameMatchType.Id);
        }

        [Test]
        public void should_select_game_by_title_when_multiple_games_share_an_imdb_id()
        {
            var otherGame = Builder<Game>.CreateNew()
                                             .With(s => s.Id = 2)
                                             .With(s => s.CleanTitle = "otherseries")
                                             .Build();

            _game.CleanTitle = "30stone";

            Mocker.GetMock<IGameService>()
                  .Setup(s => s.FindByImdbId("tt0496424"))
                  .Returns(new List<Game> { otherGame, _game });

            var result = Subject.Map(_parsedContentInfo, 0, 0, "tt0496424", 0);

            result.Game.Should().Be(_game);
        }

        [Test]
        public void should_report_ambiguous_games_when_multiple_games_share_an_imdb_id_and_title_does_not_match()
        {
            var game = Builder<Game>.CreateNew()
                                        .With(s => s.Id = 2)
                                        .With(s => s.CleanTitle = "seriesa")
                                        .Build();

            var otherGame = Builder<Game>.CreateNew()
                                             .With(s => s.Id = 3)
                                             .With(s => s.CleanTitle = "seriesb")
                                             .Build();

            Mocker.GetMock<IGameService>()
                  .Setup(s => s.FindByImdbId("tt0496424"))
                  .Returns(new List<Game> { game, otherGame });

            var result = Subject.Map(_parsedContentInfo, 0, 0, "tt0496424", 0);

            result.Game.Should().BeNull();
            result.AmbiguousGames.Should().BeEquivalentTo(new[] { game, otherGame });
        }

        [Test]
        public void should_report_ambiguous_games_when_multiple_games_share_a_tvrage_id_and_title_does_not_match()
        {
            var game = Builder<Game>.CreateNew()
                                        .With(s => s.Id = 2)
                                        .With(s => s.CleanTitle = "seriesa")
                                        .Build();

            var otherGame = Builder<Game>.CreateNew()
                                             .With(s => s.Id = 3)
                                             .With(s => s.CleanTitle = "seriesb")
                                             .Build();

            Mocker.GetMock<IGameService>()
                  .Setup(s => s.FindByTvRageId(12345))
                  .Returns(new List<Game> { game, otherGame });

            var result = Subject.Map(_parsedContentInfo, 0, 12345, null, 0);

            result.Game.Should().BeNull();
            result.AmbiguousGames.Should().BeEquivalentTo(new[] { game, otherGame });
        }
    }
}
