using FluentAssertions;
using NUnit.Framework;
using Sonarr.Api.V5.ContentFiles;

namespace NzbDrone.Api.Test.v5.ContentFiles
{
    [TestFixture]
    public class ContentFileResourceFixture
    {
        [Test]
        public void should_broadcast_content_files_under_the_name_the_frontend_listens_to()
        {
            // SignalRListener.tsx dispatches on this name, which derives from the class name
            new ContentFileResource().ResourceName.Should().Be("contentfile");
        }
    }
}
