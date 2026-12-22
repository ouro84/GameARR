using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Housekeeping.Housekeepers;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.Housekeeping.Housekeepers
{
    [TestFixture]
    public class CleanupOrphanedContentsFixture : DbTest<CleanupOrphanedContents, Content>
    {
        [Test]
        public void should_delete_orphaned_contents()
        {
            var content = Builder<Content>.CreateNew()
                                          .BuildNew();

            Db.Insert(content);
            Subject.Clean();
            AllStoredModels.Should().BeEmpty();
        }

        [Test]
        public void should_not_delete_unorphaned_contents()
        {
            var game = Builder<Game>.CreateNew()
                                        .BuildNew();

            Db.Insert(game);

            var contents = Builder<Content>.CreateListOfSize(2)
                                          .TheFirst(1)
                                          .With(e => e.GameId = game.Id)
                                          .BuildListOfNew();

            Db.InsertMany(contents);
            Subject.Clean();
            AllStoredModels.Should().HaveCount(1);
            AllStoredModels.Should().Contain(e => e.GameId == game.Id);
        }
    }
}
