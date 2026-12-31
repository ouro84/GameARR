using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class MediaFileRepositoryFixture : DbTest<MediaFileRepository, ContentFile>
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
        public void get_files_by_game()
        {
            var files = Builder<ContentFile>.CreateListOfSize(10)
                .All()
                .With(c => c.Id = 0)
                .With(c => c.Languages = new List<Language> { Language.English })
                .With(c => c.Quality = new QualityModel(Quality.Bluray720p))
                .Random(4)
                .With(s => s.GameId = 12)
                .BuildListOfNew();

            Db.InsertMany(files);

            var gameFiles = Subject.GetFilesByGame(12);

            gameFiles.Should().HaveCount(4);
            gameFiles.Should().OnlyContain(c => c.GameId == 12);
        }

        // No criteria (null) means that the release is unknown, empty criteria that its name says nothing
        [Test]
        public void should_tell_unknown_criteria_from_empty_ones()
        {
            var files = Builder<ContentFile>.CreateListOfSize(3)
                .All()
                .With(c => c.Languages = new List<Language> { Language.English })
                .With(c => c.Quality = new QualityModel(Quality.Bluray720p))
                .With(c => c.Criteria = null)
                .TheFirst(1)
                .With(c => c.Criteria = new ReleaseCriteria())
                .TheNext(1)
                .With(c => c.Criteria = new ReleaseCriteria
                {
                    Languages = [Language.French],
                    IsMultiLanguage = true,
                    Regions = [Region.Europe],
                    Formats = ["ISO"],
                    IsVerifiedDump = true
                })
                .BuildListOfNew();

            Db.InsertMany(files);

            Subject.Get(files[0].Id).Criteria.Should().BeEquivalentTo(new ReleaseCriteria());
            Subject.Get(files[1].Id).Criteria.Should().BeEquivalentTo(files[1].Criteria);
            Subject.Get(files[2].Id).Criteria.Should().BeNull();
        }

        [Test]
        public void should_get_files_by_port()
        {
            var files = Builder<ContentFile>.CreateListOfSize(3)
                .All()
                .With(c => c.Languages = new List<Language> { Language.English })
                .With(c => c.Quality = new QualityModel(Quality.Bluray720p))
                .With(c => c.GameId = _game1.Id)
                .With(c => c.PlatformId = 2)
                .TheFirst(1)
                .With(c => c.PlatformId = 3)
                .TheNext(1)
                .With(c => c.GameId = _game2.Id)
                .BuildListOfNew();

            Db.InsertMany(files);

            Subject.GetFilesByPort(_game1.Id, 2).Should().ContainSingle().Which.Id.Should().Be(files[2].Id);
        }

        [Test]
        public void should_load_the_game_and_the_contents_of_a_file()
        {
            var game = Db.Insert(Builder<Game>.CreateNew().BuildNew());

            var file = Db.Insert(Builder<ContentFile>.CreateNew()
                .With(c => c.Languages = new List<Language> { Language.English })
                .With(c => c.Quality = new QualityModel(Quality.Bluray720p))
                .With(c => c.GameId = game.Id)
                .BuildNew());

            var contents = Builder<Content>.CreateListOfSize(3)
                .All()
                .With(c => c.GameId = game.Id)
                .With(c => c.ContentFileId = file.Id)
                .TheLast(1)
                .With(c => c.ContentFileId = 0)
                .BuildListOfNew();

            Db.InsertMany(contents);

            var stored = Subject.Get(file.Id);

            stored.Game.Value.Id.Should().Be(game.Id);
            stored.Contents.Value.Select(c => c.Id).Should().BeEquivalentTo(new[] { contents[0].Id, contents[1].Id });
        }

        [Test]
        public void should_get_the_criteria_of_the_files_whose_release_is_known()
        {
            var files = Builder<ContentFile>.CreateListOfSize(2)
                .All()
                .With(c => c.PlatformId = 3)
                .With(c => c.Quality = new QualityModel(Quality.Bluray1080p))
                .With(c => c.Languages = new List<Language> { Language.English })
                .TheFirst(1)
                .With(c => c.Criteria = new ReleaseCriteria { Languages = [Language.French], Formats = ["ISO"] })
                .TheLast(1)
                .With(c => c.Criteria = null)
                .BuildListOfNew();

            Db.InsertMany(files);

            var file = Subject.GetCriteriaOfFiles().Should().ContainSingle().Subject;

            file.Id.Should().Be(files[0].Id);
            file.PlatformId.Should().Be(3);
            file.Criteria.Should().BeEquivalentTo(files[0].Criteria);
        }

        [Test]
        public void should_delete_files_by_gameId()
        {
            var items = Builder<ContentFile>.CreateListOfSize(5)
                .TheFirst(1)
                .With(c => c.GameId = _game2.Id)
                .TheRest()
                .With(c => c.GameId = _game1.Id)
                .All()
                .With(c => c.Id = 0)
                .With(c => c.Quality = new QualityModel(Quality.Bluray1080p))
                .With(c => c.Languages = new List<Language> { Language.English })
                .BuildListOfNew();

            Db.InsertMany(items);

            Subject.DeleteForGames(new List<int> { _game1.Id });

            var removedItems = Subject.GetFilesByGame(_game1.Id);
            var nonRemovedItems = Subject.GetFilesByGame(_game2.Id);

            removedItems.Should().HaveCount(0);
            nonRemovedItems.Should().HaveCount(1);
        }
    }
}
