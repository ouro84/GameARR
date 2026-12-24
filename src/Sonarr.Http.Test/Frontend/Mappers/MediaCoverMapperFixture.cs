using System.IO;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Common.EnvironmentInfo;
using NzbDrone.Test.Common;
using Sonarr.Http.Frontend.Mappers;

namespace Sonarr.Http.Test.Frontend.Mappers
{
    [TestFixture]
    public class MediaCoverMapperFixture : TestBase<MediaCoverMapper>
    {
        [SetUp]
        public void Setup()
        {
            Mocker.GetMock<IAppFolderInfo>()
                .SetupGet(c => c.AppDataFolder)
                .Returns(TempFolder);
        }

        [TestCase("poster.jpg")]
        [TestCase("poster-250.jpg")]
        public void should_resolve_the_requested_cover_file(string filename)
        {
            var expected = Path.Combine(TempFolder, "MediaCover", "1", filename);

            Subject.Map("/MediaCover/1/" + filename).Should().Be(expected);
        }
    }
}
