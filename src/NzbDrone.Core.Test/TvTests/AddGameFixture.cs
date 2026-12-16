using System;
using System.Collections.Generic;
using System.IO;
using FizzWare.NBuilder;
using FluentAssertions;
using FluentValidation;
using FluentValidation.Results;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Exceptions;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MetadataSource;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.TvTests
{
    [TestFixture]
    public class AddGameFixture : CoreTest<AddGameService>
    {
        private Game _fakeGame;

        [SetUp]
        public void Setup()
        {
            _fakeGame = Builder<Game>
                .CreateNew()
                .With(s => s.Path = null)
                .Build();
        }

        private void GivenValidGame(int tvdbId)
        {
            Mocker.GetMock<IProvideSeriesInfo>()
                  .Setup(s => s.GetSeriesInfo(tvdbId, Language.English, It.IsAny<string>()))
                  .Returns(new Tuple<Game, List<Content>>(_fakeGame, new List<Content>()));
        }

        private void GivenValidPath()
        {
            Mocker.GetMock<IBuildFileNames>()
                  .Setup(s => s.GetSeriesFolder(It.IsAny<Game>(), null))
                  .Returns<Game, NamingConfig>((c, n) => c.Title);

            Mocker.GetMock<IAddGameValidator>()
                  .Setup(s => s.Validate(It.IsAny<Game>()))
                  .Returns(new ValidationResult());
        }

        [Test]
        public void should_be_able_to_add_a_game_without_passing_in_title()
        {
            var newGame = new Game
            {
                TvdbId = 1,
                RootFolderPath = @"C:\Test\TV",
                Language = Language.English
            };

            GivenValidGame(newGame.TvdbId);
            GivenValidPath();

            var game = Subject.AddGame(newGame);

            game.Title.Should().Be(_fakeGame.Title);
        }

        [Test]
        public void should_have_proper_path()
        {
            var newGame = new Game
                            {
                                TvdbId = 1,
                                RootFolderPath = @"C:\Test\TV",
                                Language = Language.English
                            };

            GivenValidGame(newGame.TvdbId);
            GivenValidPath();

            var game = Subject.AddGame(newGame);

            game.Path.Should().Be(Path.Combine(newGame.RootFolderPath, _fakeGame.Title));
        }

        [Test]
        public void should_throw_if_game_validation_fails()
        {
            var newGame = new Game
            {
                TvdbId = 1,
                Path = @"C:\Test\TV\Title1",
                Language = Language.English
            };

            GivenValidGame(newGame.TvdbId);

            Mocker.GetMock<IAddGameValidator>()
                  .Setup(s => s.Validate(It.IsAny<Game>()))
                  .Returns(new ValidationResult(new List<ValidationFailure>
                                                {
                                                    new ValidationFailure("Path", "Test validation failure")
                                                }));

            Assert.Throws<ValidationException>(() => Subject.AddGame(newGame));
        }

        [Test]
        public void should_throw_if_game_cannot_be_found()
        {
            var newGame = new Game
            {
                TvdbId = 1,
                Path = @"C:\Test\TV\Title1",
                Language = Language.English
            };

            Mocker.GetMock<IProvideSeriesInfo>()
                  .Setup(s => s.GetSeriesInfo(newGame.TvdbId, Language.English, It.IsAny<string>()))
                  .Throws(new SeriesNotFoundException(newGame.TvdbId));

            Mocker.GetMock<IAddGameValidator>()
                  .Setup(s => s.Validate(It.IsAny<Game>()))
                  .Returns(new ValidationResult(new List<ValidationFailure>
                                                {
                                                    new ValidationFailure("Path", "Test validation failure")
                                                }));

            Assert.Throws<ValidationException>(() => Subject.AddGame(newGame));

            ExceptionVerification.ExpectedErrors(1);
        }

        [Test]
        public void should_fetch_game_info_using_the_language_on_the_game()
        {
            var newGame = new Game
            {
                TvdbId = 1,
                RootFolderPath = @"C:\Test\TV",
                Language = Language.Spanish
            };

            Mocker.GetMock<IProvideSeriesInfo>()
                  .Setup(s => s.GetSeriesInfo(newGame.TvdbId, Language.Spanish, It.IsAny<string>()))
                  .Returns(new Tuple<Game, List<Content>>(_fakeGame, new List<Content>()));

            GivenValidPath();

            var game = Subject.AddGame(newGame);

            game.Language.Should().Be(Language.Spanish);

            Mocker.GetMock<IProvideSeriesInfo>()
                  .Verify(s => s.GetSeriesInfo(newGame.TvdbId, Language.Spanish, It.IsAny<string>()), Times.Once());
        }
    }
}
