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
    public class UpdateMultipleGamesFixture : CoreTest<GameService>
    {
        private List<Game> _games;

        [SetUp]
        public void Setup()
        {
            _games = Builder<Game>.CreateListOfSize(5)
                .All()
                .With(s => s.Monitored)
                .Build().ToList();

            Mocker.GetMock<IAutoTaggingService>()
                .Setup(s => s.GetTagChanges(It.IsAny<Game>()))
                .Returns(new AutoTaggingChanges());

            Mocker.GetMock<IContentService>()
                .Setup(s => s.GetContentsByGames(It.IsAny<List<int>>()))
                .Returns([]);
        }

        [Test]
        public void should_call_repo_updateMany()
        {
            Subject.UpdateGames(_games);

            Mocker.GetMock<IGameRepository>().Verify(v => v.UpdateMany(_games), Times.Once());
        }

        [Test]
        public void should_add_and_remove_tags()
        {
            _games[0].Tags = new HashSet<int> { 1, 2 };

            Mocker.GetMock<IAutoTaggingService>()
                .Setup(s => s.GetTagChanges(_games[0]))
                .Returns(new AutoTaggingChanges
                {
                    TagsToAdd = new HashSet<int> { 3 },
                    TagsToRemove = new HashSet<int> { 1 }
                });

            var result = Subject.UpdateGames(_games);

            result[0].Tags.Should().BeEquivalentTo(new[] { 2, 3 });
        }
    }
}
