using System.Collections.Generic;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.ParserTests.ParsingServiceTests
{
    [TestFixture]
    public class GetGameFixture : CoreTest<ParsingService>
    {
        [SetUp]
        public void Setup()
        {
            Mocker.GetMock<IGameService>()
                  .Setup(s => s.FindAllByTitle(It.IsAny<string>()))
                  .Returns(new List<Game>());

            Mocker.GetMock<IGameService>()
                  .Setup(s => s.FindAllByTitle(It.IsAny<string>(), It.IsAny<int>()))
                  .Returns(new List<Game>());
        }

        [Test]
        public void should_use_passed_in_title_when_it_cannot_be_parsed()
        {
            const string title = "30 Stone";

            Subject.GetGame(title);

            Mocker.GetMock<IGameService>()
                  .Verify(s => s.FindAllByTitle(title), Times.Once());
        }

        [Test]
        public void should_use_parsed_game_title()
        {
            const string title = "30.Stone.S01E01.720p.hdtv";

            Subject.GetGame(title);

            Mocker.GetMock<IGameService>()
                  .Verify(s => s.FindAllByTitle(Parser.Parser.ParseTitle(title).GameTitle), Times.Once());
        }

        [Test]
        public void should_fallback_to_title_without_year_and_year_when_title_lookup_fails()
        {
            const string title = "Show.2004.S01E01.720p.hdtv";
            var parsedContentInfo = Parser.Parser.ParseTitle(title);

            Subject.GetGame(title);

            Mocker.GetMock<IGameService>()
                  .Verify(s => s.FindAllByTitle(parsedContentInfo.GameTitleInfo.TitleWithoutYear,
                                             parsedContentInfo.GameTitleInfo.Year),
                      Times.Once());
        }

        [Test]
        public void should_report_ambiguous_games_when_title_matches_multiple_games()
        {
            var game = new Game { Id = 1, Title = "30 Stone", TvdbId = 100 };
            var otherGame = new Game { Id = 2, Title = "30 Stone", TvdbId = 200 };

            Mocker.GetMock<IGameService>().Setup(v => v.FindAllByTitle("30 Stone")).Returns(new List<Game> { game, otherGame });

            var result = Subject.GetGameMatch("30.Stone.S01E01.720p.hdtv");

            result.Game.Should().BeNull();
            result.AmbiguousGames.Should().BeEquivalentTo(new[] { game, otherGame });
        }

        [Test]
        public void should_parse_concatenated_title()
        {
            var game = new Game { TvdbId = 100 };
            Mocker.GetMock<IGameService>().Setup(v => v.FindAllByTitle("Welcome")).Returns(new List<Game> { game });

            var result = Subject.GetGame("Welcome (Mairimashita).S01E01.720p.WEB-DL-Viva");

            result.Should().NotBeNull();
            result.TvdbId.Should().Be(100);
        }

        [Test]
        public void should_report_title_match_type_when_matched_by_title()
        {
            var game = new Game { Id = 1, TvdbId = 100 };

            Mocker.GetMock<IGameService>().Setup(v => v.FindAllByTitle("30 Stone")).Returns(new List<Game> { game });

            var result = Subject.GetGameMatch("30.Stone.S01E01.720p.hdtv");

            result.Game.Should().Be(game);
            result.MatchType.Should().Be(GameMatchType.Title);
        }
    }
}
