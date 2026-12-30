using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using FluentValidation;
using FluentValidation.Results;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Exceptions;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MetadataSource;
using NzbDrone.Core.MetadataSource.Igdb;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.TvTests
{
    [TestFixture]
    public class AddGameFixture : CoreTest<AddGameService>
    {
        private const int IgdbId = 1802;

        private Game _fakeGame;
        private Game _newGame;

        [SetUp]
        public void Setup()
        {
            _fakeGame = Builder<Game>
                .CreateNew()
                .With(s => s.IgdbId = IgdbId)
                .With(s => s.Path = null)
                .With(s => s.Ports = new List<Port>
                {
                    new Port { PlatformId = 1, Title = "SNES", Monitored = true },
                    new Port { PlatformId = 2, Title = "DS", Monitored = true }
                })
                .Build();

            _newGame = new Game
            {
                IgdbId = IgdbId,
                RootFolderPath = @"C:\Test\Games".AsOsAgnostic(),
                Language = Language.English
            };

            Mocker.GetMock<IProvideGameInfo>()
                  .Setup(s => s.GetGameInfo(IgdbId))
                  .Returns(new Tuple<Game, List<Content>>(_fakeGame, new List<Content>()));

            Mocker.GetMock<IGameService>()
                  .Setup(s => s.AddGames(It.IsAny<List<Game>>()))
                  .Returns<List<Game>>(games => games);

            Mocker.GetMock<IBuildFileNames>()
                  .Setup(s => s.GetSeriesFolder(It.IsAny<Game>(), null))
                  .Returns<Game, NamingConfig>((c, n) => c.Title);

            Mocker.GetMock<IAddGameValidator>()
                  .Setup(s => s.Validate(It.IsAny<Game>()))
                  .Returns(new ValidationResult());
        }

        private void GivenLibrary(params int[] igdbIds)
        {
            Mocker.GetMock<IGameService>()
                  .Setup(s => s.AllGameIgdbIds())
                  .Returns(igdbIds.ToDictionary(id => id + 5000));
        }

        [Test]
        public void should_be_able_to_add_a_game_without_passing_in_title()
        {
            var game = Subject.AddGame(_newGame);

            game.Title.Should().Be(_fakeGame.Title);
            game.IgdbId.Should().Be(IgdbId);
        }

        [Test]
        public void should_have_proper_path()
        {
            var game = Subject.AddGame(_newGame);

            game.Path.Should().Be(Path.Combine(_newGame.RootFolderPath, _fakeGame.Title));
        }

        [Test]
        public void should_throw_if_game_validation_fails()
        {
            Mocker.GetMock<IAddGameValidator>()
                  .Setup(s => s.Validate(It.IsAny<Game>()))
                  .Returns(new ValidationResult(new List<ValidationFailure>
                                                {
                                                    new ValidationFailure("Path", "Test validation failure")
                                                }));

            Assert.Throws<ValidationException>(() => Subject.AddGame(_newGame));
        }

        [Test]
        public void should_give_the_reason_if_game_cannot_be_found()
        {
            Mocker.GetMock<IProvideGameInfo>()
                  .Setup(s => s.GetGameInfo(IgdbId))
                  .Throws(new GameNotFoundException(IgdbId, "The reason."));

            var failure = Assert.Throws<ValidationException>(() => Subject.AddGame(_newGame)).Errors.Single();

            failure.PropertyName.Should().Be("IgdbId");
            failure.ErrorMessage.Should().Contain("The reason.");

            ExceptionVerification.ExpectedErrors(1);
        }

        [Test]
        public void should_let_an_igdb_failure_through()
        {
            Mocker.GetMock<IProvideGameInfo>()
                  .Setup(s => s.GetGameInfo(IgdbId))
                  .Throws(new IgdbException("The IGDB keys are missing."));

            Assert.Throws<IgdbException>(() => Subject.AddGame(_newGame));

            Mocker.GetMock<IGameService>().Verify(v => v.AddGame(It.IsAny<Game>()), Times.Never());
        }

        [Test]
        public void should_use_the_ports_of_the_entry_when_none_are_given()
        {
            var game = Subject.AddGame(_newGame);

            game.Ports.Select(p => (p.PlatformId, p.Title, p.Monitored)).Should().Equal((1, "SNES", true), (2, "DS", true));
        }

        [Test]
        public void should_keep_the_monitoring_of_the_given_ports()
        {
            _newGame.MonitorNewItems = NewItemMonitorTypes.All;
            _newGame.Ports = new List<Port>
            {
                new Port { PlatformId = 1, Monitored = false },
                new Port { PlatformId = 2, Monitored = true }
            };

            var game = Subject.AddGame(_newGame);

            game.Ports.Select(p => (p.PlatformId, p.Title, p.Monitored)).Should().Equal((1, "SNES", false), (2, "DS", true));
        }

        [Test]
        public void should_ignore_a_given_port_that_is_not_on_the_entry()
        {
            _newGame.Ports = new List<Port>
            {
                new Port { PlatformId = 1, Monitored = true },
                new Port { PlatformId = 2, Monitored = true },
                new Port { PlatformId = 3, Monitored = true }
            };

            Subject.AddGame(_newGame).Ports.Select(p => p.PlatformId).Should().Equal(1, 2);
        }

        [TestCase(NewItemMonitorTypes.All, true)]
        [TestCase(NewItemMonitorTypes.None, false)]
        public void should_treat_a_port_that_was_not_given_as_a_new_one(NewItemMonitorTypes monitorNewItems, bool expected)
        {
            _newGame.MonitorNewItems = monitorNewItems;
            _newGame.Ports = new List<Port> { new Port { PlatformId = 1, Monitored = true } };

            Subject.AddGame(_newGame).Ports.Single(p => p.PlatformId == 2).Monitored.Should().Be(expected);
        }

        [Test]
        public void should_add_several_games()
        {
            GivenLibrary(7346);

            Subject.AddGames(new List<Game> { _newGame }).Should().ContainSingle(g => g.IgdbId == IgdbId);
        }

        [Test]
        public void should_not_add_a_game_that_is_already_in_the_library()
        {
            GivenLibrary(IgdbId);

            Subject.AddGames(new List<Game> { _newGame }).Should().BeEmpty();
        }

        [Test]
        public void should_not_add_the_same_game_twice()
        {
            GivenLibrary();

            Subject.AddGames(new List<Game> { _newGame, _newGame }).Should().ContainSingle();
        }
    }
}
