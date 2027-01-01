using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.AutoTagging;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.TvTests.GameServiceTests
{
    [TestFixture]
    public class UpdateGameFixture : CoreTest<GameService>
    {
        private Game _fakeGame;
        private Game _existingGame;

        [SetUp]
        public void Setup()
        {
            _fakeGame = Builder<Game>.CreateNew().Build();
            _existingGame = Builder<Game>.CreateNew().Build();

            _fakeGame.Ports = new List<Port>
            {
                new Port { PlatformId = 1, Monitored = true },
                new Port { PlatformId = 2, Monitored = true }
            };

            _existingGame.Ports = new List<Port>
            {
                new Port { PlatformId = 1, Monitored = true },
                new Port { PlatformId = 2, Monitored = true }
            };

            Mocker.GetMock<IAutoTaggingService>()
                .Setup(s => s.GetTagChanges(It.IsAny<Game>()))
                .Returns(new AutoTaggingChanges());

            Mocker.GetMock<IContentService>()
                .Setup(s => s.GetContentsByGames(It.IsAny<List<int>>()))
                .Returns([]);

            Mocker.GetMock<IGameRepository>()
                .Setup(s => s.Update(It.IsAny<Game>()))
                .Returns<Game>(r => r);
        }

        private void GivenExistingGame()
        {
            Mocker.GetMock<IGameRepository>()
                  .Setup(s => s.Get(It.IsAny<int>()))
                  .Returns(_existingGame);
        }

        [Test]
        public void should_not_update_contents_if_port_hasnt_changed()
        {
            GivenExistingGame();

            Subject.UpdateGame(_fakeGame);

            Mocker.GetMock<IContentService>()
                  .Verify(v => v.SetContentMonitoredByPort(_fakeGame.Id, It.IsAny<int>(), It.IsAny<bool>()), Times.Never());
        }

        [Test]
        public void should_update_game_when_it_changes()
        {
            GivenExistingGame();
            var platformId = 1;
            var monitored = false;

            _fakeGame.Ports.Single(s => s.PlatformId == platformId).Monitored = monitored;

            Subject.UpdateGame(_fakeGame);

            Mocker.GetMock<IContentService>()
                  .Verify(v => v.SetContentMonitoredByPort(_fakeGame.Id, platformId, monitored), Times.Once());

            Mocker.GetMock<IContentService>()
                  .Verify(v => v.SetContentMonitoredByPort(_fakeGame.Id, It.IsAny<int>(), It.IsAny<bool>()), Times.Once());
        }

        [Test]
        public void should_add_and_remove_tags()
        {
            GivenExistingGame();
            var platformId = 1;
            var monitored = false;

            _fakeGame.Tags = new HashSet<int> { 1, 2 };
            _fakeGame.Ports.Single(s => s.PlatformId == platformId).Monitored = monitored;

            Mocker.GetMock<IAutoTaggingService>()
                .Setup(s => s.GetTagChanges(_fakeGame))
                .Returns(new AutoTaggingChanges
                {
                    TagsToAdd = new HashSet<int> { 3 },
                    TagsToRemove = new HashSet<int> { 1 }
                });

            var result = Subject.UpdateGame(_fakeGame);

            result.Tags.Should().BeEquivalentTo(new[] { 2, 3 });
        }
    }
}
