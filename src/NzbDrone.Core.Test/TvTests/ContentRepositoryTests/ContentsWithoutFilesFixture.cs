using System;
using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.TvTests.ContentRepositoryTests
{
    [TestFixture]
    public class ContentsWithoutFilesFixture : DbTest<ContentRepository, Content>
    {
        private Game _monitoredGame;
        private Game _unmonitoredGame;
        private PagingSpec<Content> _pagingSpec;

        [SetUp]
        public void Setup()
        {
            _monitoredGame = Builder<Game>.CreateNew()
                                        .With(s => s.Id = 0)
                                        .With(s => s.TvRageId = RandomNumber)
                                        .With(s => s.Runtime = 30)
                                        .With(s => s.Monitored = true)
                                        .With(s => s.Tags = new HashSet<int> { 10, 20 })
                                        .With(s => s.TitleSlug = "Title3")
                                        .Build();

            _unmonitoredGame = Builder<Game>.CreateNew()
                                        .With(s => s.Id = 0)
                                        .With(s => s.TvdbId = RandomNumber)
                                        .With(s => s.Runtime = 30)
                                        .With(s => s.Monitored = false)
                                        .With(s => s.Tags = new HashSet<int> { 30 })
                                        .With(s => s.TitleSlug = "Title2")
                                        .Build();

            _monitoredGame.Id = Db.Insert(_monitoredGame).Id;
            _unmonitoredGame.Id = Db.Insert(_unmonitoredGame).Id;

            _pagingSpec = new PagingSpec<Content>
                              {
                                  Page = 1,
                                  PageSize = 10,
                                  SortKey = "ReleaseDate",
                                  SortDirection = SortDirection.Ascending
                              };

            var monitoredGameContents = Builder<Content>.CreateListOfSize(3)
                                           .All()
                                           .With(e => e.Id = 0)
                                           .With(e => e.GameId = _monitoredGame.Id)
                                           .With(e => e.EpisodeFileId = 0)
                                           .With(e => e.ReleaseDate = DateTime.Now.AddDays(-5))
                                           .With(e => e.Monitored = true)
                                           .TheFirst(1)
                                           .With(e => e.Monitored = false)
                                           .TheLast(1)
                                           .With(e => e.PlatformId = 0)
                                           .Build();

            var unmonitoredGameContents = Builder<Content>.CreateListOfSize(3)
                                           .All()
                                           .With(e => e.Id = 0)
                                           .With(e => e.GameId = _unmonitoredGame.Id)
                                           .With(e => e.EpisodeFileId = 0)
                                           .With(e => e.ReleaseDate = DateTime.Now.AddDays(-5))
                                           .With(e => e.Monitored = true)
                                           .TheFirst(1)
                                           .With(e => e.Monitored = false)
                                           .TheLast(1)
                                           .With(e => e.PlatformId = 0)
                                           .Build();

            var unreleasedContents           = Builder<Content>.CreateListOfSize(1)
                                           .All()
                                           .With(e => e.Id = 0)
                                           .With(e => e.GameId = _monitoredGame.Id)
                                           .With(e => e.EpisodeFileId = 0)
                                           .With(e => e.ReleaseDate = DateTime.Now.AddDays(5))
                                           .With(e => e.Monitored = true)
                                           .Build();

            Db.InsertMany(monitoredGameContents);
            Db.InsertMany(unmonitoredGameContents);
            Db.InsertMany(unreleasedContents);
        }

        private void GivenMonitoredFilterExpression()
        {
            _pagingSpec.FilterExpressions.Add(e => e.Monitored == true && e.Game.Monitored == true);
        }

        private void GivenUnmonitoredFilterExpression()
        {
            _pagingSpec.FilterExpressions.Add(e => e.Monitored == false || e.Game.Monitored == false);
        }

        [Test]
        public void should_get_monitored_contents()
        {
            GivenMonitoredFilterExpression();

            var contents = Subject.ContentsWithoutFiles(_pagingSpec, false);

            contents.Records.Should().HaveCount(1);
        }

        [Test]
        [Ignore("Specials not implemented")]
        public void should_get_episode_including_specials()
        {
            var contents = Subject.ContentsWithoutFiles(_pagingSpec, true);

            contents.Records.Should().HaveCount(2);
        }

        [Test]
        public void should_not_include_unmonitored_contents()
        {
            GivenMonitoredFilterExpression();

            var contents = Subject.ContentsWithoutFiles(_pagingSpec, false);

            contents.Records.Should().NotContain(e => e.Monitored == false);
        }

        [Test]
        public void should_not_contain_unmonitored_game()
        {
            GivenMonitoredFilterExpression();

            var contents = Subject.ContentsWithoutFiles(_pagingSpec, false);

            contents.Records.Should().NotContain(e => e.GameId == _unmonitoredGame.Id);
        }

        [Test]
        public void should_not_return_unaired()
        {
            var contents = Subject.ContentsWithoutFiles(_pagingSpec, false);

            contents.TotalRecords.Should().Be(4);
        }

        [Test]
        public void should_not_return_contents_on_air()
        {
            var onAirContent = Builder<Content>.CreateNew()
                                               .With(e => e.Id = 0)
                                               .With(e => e.GameId = _monitoredGame.Id)
                                               .With(e => e.EpisodeFileId = 0)
                                               .With(e => e.ReleaseDate = DateTime.Now.AddMinutes(-15))
                                               .With(e => e.Monitored = true)
                                               .Build();

            Db.Insert(onAirContent);

            var contents = Subject.ContentsWithoutFiles(_pagingSpec, false);

            contents.TotalRecords.Should().Be(4);
            contents.Records.Where(e => e.Id == onAirContent.Id).Should().BeEmpty();
        }

        [Test]
        public void should_filter_by_game_tags_when_provided()
        {
            GivenMonitoredFilterExpression();

            var contents = Subject.ContentsWithoutFiles(_pagingSpec, false, new HashSet<int> { 10 });

            contents.Records.Should().NotBeEmpty();
            contents.Records.Should().OnlyContain(e => e.GameId == _monitoredGame.Id);
        }

        [Test]
        public void should_filter_by_game_tags_with_unmonitored_game()
        {
            GivenUnmonitoredFilterExpression();

            var contents = Subject.ContentsWithoutFiles(_pagingSpec, false, new HashSet<int> { 30 });

            contents.Records.Should().OnlyContain(e => e.GameId == _unmonitoredGame.Id);
        }

        [Test]
        public void should_match_no_games_when_tag_id_unknown()
        {
            GivenMonitoredFilterExpression();

            var contents = Subject.ContentsWithoutFiles(_pagingSpec, false, new HashSet<int> { 9999 });

            contents.Records.Should().BeEmpty();
        }

        [Test]
        public void should_ignore_empty_tag_list()
        {
            GivenMonitoredFilterExpression();

            var withFilter = Subject.ContentsWithoutFiles(_pagingSpec, false, new HashSet<int>());
            var withNull = Subject.ContentsWithoutFiles(_pagingSpec, false, null);

            withFilter.TotalRecords.Should().Be(withNull.TotalRecords);
        }
    }
}
