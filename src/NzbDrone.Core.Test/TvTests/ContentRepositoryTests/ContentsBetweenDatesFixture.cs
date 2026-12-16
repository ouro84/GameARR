using System;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.TvTests.ContentRepositoryTests
{
    [TestFixture]
    public class ContentsBetweenDatesFixture : DbTest<ContentRepository, Content>
    {
        [SetUp]
        public void Setup()
        {
            var game = Builder<Game>.CreateNew()
                                        .With(s => s.Id = 0)
                                        .With(s => s.Runtime = 30)
                                        .With(s => s.Monitored = true)
                                        .Build();

            game.Id = Db.Insert(game).Id;

            var content = Builder<Content>.CreateNew()
                                          .With(e => e.Id = 0)
                                          .With(e => e.GameId = game.Id)
                                          .With(e => e.Monitored = true)
                                          .Build();

            Db.Insert(content);
        }

        [Test]
        public void should_get_contents()
        {
            var contents = Subject.ContentsBetweenDates(DateTime.Today.AddDays(-1), DateTime.Today.AddDays(3), false, true);
            contents.Should().HaveCount(1);
        }
    }
}
