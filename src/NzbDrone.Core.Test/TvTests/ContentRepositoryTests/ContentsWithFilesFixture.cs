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
        private List<ContentFile> _contentFiles;

        [SetUp]
        public void Setup()
        {
            _contentFiles = Builder<ContentFile>.CreateListOfSize(5)
                                                .All()
                                                .With(c => c.Quality = new QualityModel())
                                                .With(c => c.Languages = new List<Language> { Language.English })
                                                .BuildListOfNew();

            Db.InsertMany(_contentFiles);

            _contents = Builder<Content>.CreateListOfSize(10)
                                        .All()
                                        .With(e => e.ContentFileId = 0)
                                        .With(e => e.GameId = GAME_ID)
                                        .BuildListOfNew()
                                        .ToList();

            for (var i = 0; i < _contentFiles.Count; i++)
            {
                _contents[i].ContentFileId = _contentFiles[i].Id;
            }

            Db.InsertMany(_contents);
        }

        [Test]
        public void should_only_get_files_that_have_content_files()
        {
            var result = Subject.ContentsWithFiles(GAME_ID);

            result.Should().OnlyContain(e => e.ContentFileId > 0);
            result.Should().HaveCount(_contentFiles.Count);
        }

        [Test]
        public void should_only_contain_contents_for_the_given_game()
        {
            var contentFile = Builder<ContentFile>.CreateNew()
                                                  .With(f => f.RelativePath = "another path")
                                                  .With(c => c.Quality = new QualityModel())
                                                  .With(c => c.Languages = new List<Language> { Language.English })
                                                  .BuildNew();

            Db.Insert(contentFile);

            var content = Builder<Content>.CreateNew()
                                          .With(e => e.GameId = GAME_ID + 10)
                                          .With(e => e.ContentFileId = contentFile.Id)
                                          .BuildNew();

            Db.Insert(content);

            Subject.ContentsWithFiles(content.GameId).Should().OnlyContain(e => e.GameId == content.GameId);
        }

        [Test]
        public void should_have_content_file_loaded()
        {
            Subject.ContentsWithFiles(GAME_ID).Should().OnlyContain(e => e.ContentFile.IsLoaded);
        }

        [Test]
        public void should_load_the_file_linked_to_each_content()
        {
            var result = Subject.ContentsWithFiles(GAME_ID);

            result.Select(e => e.ContentFile.Value.Id).Should().BeEquivalentTo(_contentFiles.Select(f => f.Id));
            result.Should().OnlyContain(e => e.ContentFile.Value.Id == e.ContentFileId);
        }
    }
}
