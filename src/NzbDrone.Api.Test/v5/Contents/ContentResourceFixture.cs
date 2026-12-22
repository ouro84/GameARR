using FluentAssertions;
using NUnit.Framework;
using Sonarr.Api.V5.Contents;

namespace NzbDrone.Api.Test.v5.Contents
{
    [TestFixture]
    public class ContentResourceFixture
    {
        [Test]
        public void should_broadcast_contents_under_the_name_the_frontend_listens_to()
        {
            // SignalRListener.tsx dispatches on this name, which derives from the class name
            new ContentResource().ResourceName.Should().Be("content");
        }
    }
}
