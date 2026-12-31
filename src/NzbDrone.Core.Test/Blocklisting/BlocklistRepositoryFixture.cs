using System;
using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Blocklisting;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.Blocklisting
{
    [TestFixture]
    public class BlocklistRepositoryFixture : DbTest<BlocklistRepository, Blocklist>
    {
        private Blocklist _blocklist;
        private Game _game1;
        private Game _game2;

        [SetUp]
        public void Setup()
        {
            _blocklist = new Blocklist
                     {
                         GameId = 12345,
                         ContentIds = new List<int> { 1 },
                         Quality = new QualityModel(Quality.Bluray720p),
                         Languages = new List<Language> { Language.English },
                         SourceTitle = "game.title",
                         Date = DateTime.UtcNow
                     };

            _game1 = Builder<Game>.CreateNew()
                                      .With(s => s.Id = 7)
                                      .Build();

            _game2 = Builder<Game>.CreateNew()
                                      .With(s => s.Id = 8)
                                      .Build();
        }

        [Test]
        public void should_be_able_to_write_to_database()
        {
            Subject.Insert(_blocklist);
            Subject.All().Should().HaveCount(1);
        }

        [Test]
        public void should_should_have_content_ids()
        {
            Subject.Insert(_blocklist);

            Subject.All().First().ContentIds.Should().Contain(_blocklist.ContentIds);
        }

        [Test]
        public void should_read_back_the_criteria()
        {
            _blocklist.Criteria = new ReleaseCriteria { Regions = [Region.Europe], Formats = ["ISO"] };

            Subject.Insert(_blocklist);

            Subject.All().Single().Criteria.Should().BeEquivalentTo(_blocklist.Criteria);
        }

        [Test]
        public void should_read_back_the_game_id()
        {
            Subject.Insert(_blocklist);

            Subject.All().Single().GameId.Should().Be(_blocklist.GameId);
        }

        [Test]
        public void should_check_for_blocklisted_title_case_insensative()
        {
            Subject.Insert(_blocklist);

            Subject.BlocklistedByTitle(_blocklist.GameId, _blocklist.SourceTitle.ToUpperInvariant()).Should().HaveCount(1);
        }

        [Test]
        public void should_get_a_page_with_the_game_of_each_release()
        {
            var game = _game1;
            game.Id = 0;
            game.Id = Db.Insert(game).Id;

            var releases = Builder<Blocklist>.CreateListOfSize(3)
                .All()
                .With(c => c.GameId = game.Id)
                .With(c => c.Quality = new QualityModel())
                .With(c => c.Languages = new List<Language>())
                .With(c => c.ContentIds = new List<int> { 1 })
                .BuildListOfNew();

            Db.InsertMany(releases);

            var page = Subject.GetPaged(new PagingSpec<Blocklist>
            {
                Page = 1,
                PageSize = 2,
                SortKey = "sourceTitle",
                SortDirection = SortDirection.Descending
            });

            page.TotalRecords.Should().Be(3);
            page.Records.Select(r => r.SourceTitle).Should().Equal("SourceTitle3", "SourceTitle2");
            page.Records.Should().OnlyContain(r => r.Game.Id == game.Id);
        }

        [Test]
        public void should_delete_blocklists_by_gameId()
        {
            var blocklistItems = Builder<Blocklist>.CreateListOfSize(5)
                .TheFirst(1)
                .With(c => c.GameId = _game2.Id)
                .TheRest()
                .With(c => c.GameId = _game1.Id)
                .All()
                .With(c => c.Quality = new QualityModel())
                .With(c => c.Languages = new List<Language>())
                .With(c => c.ContentIds = new List<int> { 1 })
                .BuildListOfNew();

            Db.InsertMany(blocklistItems);

            Subject.DeleteForGameIds(new List<int> { _game1.Id });

            var removedGameBlocklists = Subject.BlocklistedByGame(_game1.Id);
            var nonRemovedGameBlocklists = Subject.BlocklistedByGame(_game2.Id);

            removedGameBlocklists.Should().HaveCount(0);
            nonRemovedGameBlocklists.Should().HaveCount(1);
        }
    }
}
