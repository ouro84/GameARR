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
        private SingleContentSearchCriteria _singleContentSearchCriteria;

        [SetUp]
        public void Setup()
        {
            _game = Builder<Game>.CreateNew()
                .With(s => s.Title = "30 Stone")
                .With(s => s.CleanTitle = "30stone")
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

            _singleContentSearchCriteria = new SingleContentSearchCriteria
            {
                Game = _game,
                ContentNumber = _contents.First().ContentNumber,
                PlatformId = _contents.First().PlatformId,
                Contents = _contents
            };

            Mocker.GetMock<IContentService>()
                  .Setup(s => s.GetContentByGame(It.IsAny<int>()))
                  .Returns(new List<Content>());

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

        private void GivenParseResultGameDoesntMatchSearchCriteria()
        {
            _parsedContentInfo.GameTitle = "Another Name";
        }

        [Test]
        public void should_lookup_game_by_name()
        {
            GivenMatchByGameTitle();

            Subject.Map(_parsedContentInfo);

            Mocker.GetMock<IGameService>()
                  .Verify(v => v.FindAllByTitle(It.IsAny<string>()), Times.Once());
        }

        [Test]
        public void should_find_a_game_by_its_title_alone()
        {
            GivenParseResultGameDoesntMatchSearchCriteria();

            Subject.Map(_parsedContentInfo, _singleContentSearchCriteria).Game.Should().BeNull();
        }

        [Test]
        public void should_use_search_criteria_game_title()
        {
            GivenMatchByGameTitle();

            Subject.Map(_parsedContentInfo, _singleContentSearchCriteria);

            Mocker.GetMock<IGameService>()
                  .Verify(v => v.FindAllByTitle(It.IsAny<string>()), Times.Never());
        }

        [Test]
        public void should_FindByTitle_when_search_criteria_matching_fails()
        {
            GivenParseResultGameDoesntMatchSearchCriteria();

            Subject.Map(_parsedContentInfo, _singleContentSearchCriteria);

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

            Subject.Map(_parsedContentInfo, _singleContentSearchCriteria);

            Mocker.GetMock<IGameService>()
                  .Verify(v => v.FindAllByTitle(It.IsAny<string>(), It.IsAny<int>()), Times.Once());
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

            var result = Subject.Map(_parsedContentInfo);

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

            var result = Subject.Map(_parsedContentInfo);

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

            var result = Subject.Map(_parsedContentInfo);

            result.Game.Should().BeNull();
            result.AmbiguousGames.Should().BeEquivalentTo(new[] { _game, otherGame });
        }
    }
}
