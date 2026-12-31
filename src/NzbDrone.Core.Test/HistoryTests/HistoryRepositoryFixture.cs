using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Download;
using NzbDrone.Core.History;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.HistoryTests
{
    [TestFixture]
    public class HistoryRepositoryFixture : DbTest<HistoryRepository, ContentHistory>
    {
        private Game _game1;
        private Game _game2;

        [SetUp]
        public void Setup()
        {
            _game1 = Builder<Game>.CreateNew()
                                      .With(s => s.Id = 7)
                                      .Build();

            _game2 = Builder<Game>.CreateNew()
                                      .With(s => s.Id = 8)
                                      .Build();
        }

        [Test]
        public void should_read_write_dictionary()
        {
            var history = Builder<ContentHistory>.CreateNew()
                .With(c => c.Languages = new List<Language> { Language.English })
                .With(c => c.Quality = new QualityModel())
                .BuildNew();

            history.Data.Add("key1", "value1");
            history.Data.Add("key2", "value2");

            Subject.Insert(history);

            StoredModel.Data.Should().HaveCount(2);
        }

        [Test]
        public void should_read_back_the_criteria()
        {
            var history = Builder<ContentHistory>.CreateNew()
                .With(c => c.Languages = new List<Language> { Language.English })
                .With(c => c.Quality = new QualityModel())
                .With(c => c.Criteria = new ReleaseCriteria { Regions = [Region.Europe], Formats = ["ISO"] })
                .BuildNew();

            Subject.Insert(history);

            StoredModel.Criteria.Should().BeEquivalentTo(history.Criteria);
        }

        [Test]
        public void should_get_history_of_a_content()
        {
            var game = Builder<Game>.CreateNew().BuildNew();
            Db.Insert(game);

            var content = Builder<Content>.CreateNew()
                .With(c => c.GameId = game.Id)
                .BuildNew();
            Db.Insert(content);

            var history = Builder<ContentHistory>.CreateNew()
                .With(h => h.Languages = new List<Language> { Language.English })
                .With(h => h.Quality = new QualityModel())
                .With(h => h.GameId = game.Id)
                .With(h => h.ContentId = content.Id)
                .BuildNew();

            Subject.Insert(history);

            var stored = Subject.GetByContent(content.Id, null).Single();

            stored.GameId.Should().Be(game.Id);
            stored.ContentId.Should().Be(content.Id);
        }

        [Test]
        public void should_get_history_of_a_game_with_its_contents()
        {
            var game = Builder<Game>.CreateNew().BuildNew();
            Db.Insert(game);

            var content = Builder<Content>.CreateNew()
                .With(c => c.GameId = game.Id)
                .With(c => c.PlatformId = 3)
                .BuildNew();
            Db.Insert(content);

            var history = Builder<ContentHistory>.CreateNew()
                .With(h => h.Languages = new List<Language> { Language.English })
                .With(h => h.Quality = new QualityModel())
                .With(h => h.GameId = game.Id)
                .With(h => h.ContentId = content.Id)
                .BuildNew();

            Subject.Insert(history);

            // The API needs the Platform of the Content to find the Preference Profile
            var stored = Subject.GetByGame(game.Id, null).Single();

            stored.Id.Should().Be(history.Id);
            stored.Content.PlatformId.Should().Be(3);
        }

        [Test]
        public void should_get_download_history()
        {
            var historyBluray = Builder<ContentHistory>.CreateNew()
                .With(c => c.Languages = new List<Language> { Language.English })
                .With(c => c.Quality = new QualityModel(Quality.Bluray1080p))
                .With(c => c.GameId = 12)
                .With(c => c.EventType = ContentHistoryEventType.Grabbed)
                .BuildNew();

            var historyDvd = Builder<ContentHistory>.CreateNew()
                .With(c => c.Languages = new List<Language> { Language.English })
                .With(c => c.Quality = new QualityModel(Quality.DVD))
                .With(c => c.GameId = 12)
                .With(c => c.EventType = ContentHistoryEventType.Grabbed)
             .BuildNew();

            Subject.Insert(historyBluray);
            Subject.Insert(historyDvd);

            var downloadHistory = Subject.FindDownloadHistory(12, new QualityModel(Quality.Bluray1080p));

            downloadHistory.Should().HaveCount(1);
        }

        [Test]
        public void should_delete_history_items_by_gameId()
        {
            var items = Builder<ContentHistory>.CreateListOfSize(5)
                .TheFirst(1)
                .With(c => c.GameId = _game2.Id)
                .TheRest()
                .With(c => c.GameId = _game1.Id)
                .All()
                .With(c => c.Id = 0)
                .With(c => c.Quality = new QualityModel(Quality.Bluray1080p))
                .With(c => c.Languages = new List<Language> { Language.English })
                .With(c => c.EventType = ContentHistoryEventType.Grabbed)
                .BuildListOfNew();

            Db.InsertMany(items);

            Subject.DeleteForGames(new List<int> { _game1.Id });

            var dbItems = Subject.All();
            var removedItems = dbItems.Where(h => h.GameId == _game1.Id);
            var nonRemovedItems = dbItems.Where(h => h.GameId == _game2.Id);

            removedItems.Should().HaveCount(0);
            nonRemovedItems.Should().HaveCount(1);
        }

        [Test]
        public void should_read_back_the_match_type_of_a_grab()
        {
            Mocker.SetConstant<IHistoryRepository>(Subject);

            var remoteContent = new RemoteContent
            {
                GameMatchType = GameMatchType.Alias,
                ParsedContentInfo = new ParsedContentInfo { Quality = new QualityModel(Quality.Bluray1080p) },
                Release = new ReleaseInfo { Title = "Game.Title-GROUP" },
                Contents = [new Content { Id = 1, GameId = 2 }],
                Languages = [Language.English]
            };

            Mocker.Resolve<HistoryService>().Handle(new ContentGrabbedEvent(remoteContent));

            var stored = Subject.All().Single();

            stored.Data[ContentHistory.GAME_MATCH_TYPE].Should().Be("Alias");
        }
    }
}
