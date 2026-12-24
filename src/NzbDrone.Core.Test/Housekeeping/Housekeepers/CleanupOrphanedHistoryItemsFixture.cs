using System.Collections.Generic;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.History;
using NzbDrone.Core.Housekeeping.Housekeepers;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.Housekeeping.Housekeepers
{
    [TestFixture]
    public class CleanupOrphanedHistoryItemsFixture : DbTest<CleanupOrphanedHistoryItems, ContentHistory>
    {
        private Game _game;
        private Content _content;

        [SetUp]
        public void Setup()
        {
            _game = Builder<Game>.CreateNew()
                                     .BuildNew();

            _content = Builder<Content>.CreateNew()
                                       .BuildNew();
        }

        private void GivenGame()
        {
            Db.Insert(_game);
        }

        private void GivenContent()
        {
            Db.Insert(_content);
        }

        [Test]
        public void should_delete_orphaned_items_by_game()
        {
            GivenContent();

            var history = Builder<ContentHistory>.CreateNew()
                .With(h => h.Languages = new List<Language> { Language.English })
                .With(h => h.Quality = new QualityModel())
                .With(h => h.ContentId = _content.Id)
                .BuildNew();
            Db.Insert(history);

            Subject.Clean();
            AllStoredModels.Should().BeEmpty();
        }

        [Test]
        public void should_delete_orphaned_items_by_content()
        {
            GivenGame();

            var history = Builder<ContentHistory>.CreateNew()
                .With(h => h.Languages = new List<Language> { Language.English })
                .With(h => h.Quality = new QualityModel())
                .With(h => h.GameId = _game.Id)
                .BuildNew();
            Db.Insert(history);

            Subject.Clean();
            AllStoredModels.Should().BeEmpty();
        }

        [Test]
        public void should_not_delete_unorphaned_data_by_game()
        {
            GivenGame();
            GivenContent();

            var history = Builder<ContentHistory>.CreateListOfSize(2)
                .All()
                .With(h => h.Languages = new List<Language> { Language.English })
                .With(h => h.Quality = new QualityModel())
                .With(h => h.ContentId = _content.Id)
                .TheFirst(1)
                .With(h => h.GameId = _game.Id)
                .BuildListOfNew();

            Db.InsertMany(history);

            Subject.Clean();
            AllStoredModels.Should().HaveCount(1);
            AllStoredModels.Should().Contain(h => h.GameId == _game.Id);
        }

        [Test]
        public void should_not_delete_unorphaned_data_by_content()
        {
            GivenGame();
            GivenContent();

            var history = Builder<ContentHistory>.CreateListOfSize(2)
                .All()
                .With(h => h.Languages = new List<Language> { Language.English })
                .With(h => h.Quality = new QualityModel())
                .With(h => h.GameId = _game.Id)
                .TheFirst(1)
                .With(h => h.ContentId = _content.Id)
                .BuildListOfNew();

            Db.InsertMany(history);

            Subject.Clean();
            AllStoredModels.Should().HaveCount(1);
            AllStoredModels.Should().Contain(h => h.ContentId == _content.Id);
        }
    }
}
