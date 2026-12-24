using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Housekeeping.Housekeepers;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.Housekeeping.Housekeepers
{
    [TestFixture]
    public class CleanupOrphanedContentFilesFixture : DbTest<CleanupOrphanedContentFiles, ContentFile>
    {
        [Test]
        public void should_delete_orphaned_content_files()
        {
            var contentFile = Builder<ContentFile>.CreateNew()
                .With(h => h.Languages = new List<Language> { Language.English })
                .With(h => h.Quality = new QualityModel())
                .BuildNew();

            Db.Insert(contentFile);
            Subject.Clean();
            AllStoredModels.Should().BeEmpty();
        }

        [Test]
        public void should_not_delete_unorphaned_content_files()
        {
            var contentFiles = Builder<ContentFile>.CreateListOfSize(2)
                .All()
                .With(h => h.Languages = new List<Language> { Language.English })
                .With(h => h.Quality = new QualityModel())
                .BuildListOfNew();

            Db.InsertMany(contentFiles);

            var content = Builder<Content>.CreateNew()
                .With(e => e.ContentFileId = contentFiles.First().Id)
                .BuildNew();

            Db.Insert(content);

            Subject.Clean();
            AllStoredModels.Should().HaveCount(1);
            Db.All<Content>().Should().Contain(e => e.ContentFileId == AllStoredModels.First().Id);
        }
    }
}
