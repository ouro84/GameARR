using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.TvTests.ContentRepositoryTests
{
    [TestFixture]
    public class ContentsWithFilesFixture : DbTest<ContentRepository, Content>
    {
        private const int GAME_ID = 1;
        private List<Content> _contents;
        private List<EpisodeFile> _episodeFiles;

        [SetUp]
        public void Setup()
        {
            _episodeFiles = Builder<EpisodeFile>.CreateListOfSize(5)
                                                .All()
                                                .With(c => c.Quality = new QualityModel())
                                                .With(c => c.Languages = new List<Language> { Language.English })
                                                .BuildListOfNew();

            Db.InsertMany(_episodeFiles);

            _contents = Builder<Content>.CreateListOfSize(10)
                                        .All()
                                        .With(e => e.EpisodeFileId = 0)
                                        .With(e => e.GameId = GAME_ID)
                                        .BuildListOfNew()
                                        .ToList();

            for (var i = 0; i < _episodeFiles.Count; i++)
            {
                _contents[i].EpisodeFileId = _episodeFiles[i].Id;
            }

            Db.InsertMany(_contents);
        }

        [Test]
        public void should_only_get_files_that_have_content_files()
        {
            var result = Subject.ContentsWithFiles(GAME_ID);

            result.Should().OnlyContain(e => e.EpisodeFileId > 0);
            result.Should().HaveCount(_episodeFiles.Count);
        }

        [Test]
        public void should_only_contain_contents_for_the_given_game()
        {
            var episodeFile = Builder<EpisodeFile>.CreateNew()
                                                  .With(f => f.RelativePath = "another path")
                                                  .With(c => c.Quality = new QualityModel())
                                                  .With(c => c.Languages = new List<Language> { Language.English })
                                                  .BuildNew();

            Db.Insert(episodeFile);

            var content = Builder<Content>.CreateNew()
                                          .With(e => e.GameId = GAME_ID + 10)
                                          .With(e => e.EpisodeFileId = episodeFile.Id)
                                          .BuildNew();

            Db.Insert(content);

            Subject.ContentsWithFiles(content.GameId).Should().OnlyContain(e => e.GameId == content.GameId);
        }

        [Test]
        public void should_have_content_file_loaded()
        {
            Subject.ContentsWithFiles(GAME_ID).Should().OnlyContain(e => e.EpisodeFile.IsLoaded);
        }
    }
}
