using System.Collections.Generic;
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
    public class ContentsRepositoryReadFixture : DbTest<ContentRepository, Content>
    {
        private Game _game;

        [SetUp]
        public void Setup()
        {
            _game = Builder<Game>.CreateNew()
                                        .With(s => s.Runtime = 30)
                                        .BuildNew();

            Db.Insert(_game);
        }

        [Test]
        public void should_get_contents_by_file()
        {
            var contentFile = Builder<ContentFile>.CreateNew()
                .With(h => h.Quality = new QualityModel())
                .With(h => h.Languages = new List<Language> { Language.English })
                .BuildNew();

            Db.Insert(contentFile);

            var content = Builder<Content>.CreateListOfSize(2)
                                        .All()
                                        .With(e => e.GameId = _game.Id)
                                        .With(e => e.ContentFileId = contentFile.Id)
                                        .BuildListOfNew();

            Db.InsertMany(content);

            var contents = Subject.GetContentByFileId(contentFile.Id);
            contents.Should().HaveCount(2);
        }
    }
}
