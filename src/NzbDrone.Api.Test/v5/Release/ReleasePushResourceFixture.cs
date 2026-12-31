using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Indexers;
using Sonarr.Api.V5.Release;

namespace NzbDrone.Api.Test.v5.Release
{
    [TestFixture]
    public class ReleasePushResourceFixture
    {
        [TestCase(DownloadProtocol.Torrent)]
        [TestCase(DownloadProtocol.Usenet)]
        public void should_keep_the_categories_that_tell_the_platform(DownloadProtocol protocol)
        {
            new ReleasePushResource { Protocol = protocol, Categories = [4000, 4050] }.ToModel().Categories.Should().Equal(4000, 4050);
        }

        [Test]
        public void should_have_no_category_when_none_is_sent()
        {
            new ReleasePushResource().ToModel().Categories.Should().BeEmpty();
        }

        [Test]
        public void should_accept_null_categories()
        {
            new ReleasePushResource { Categories = null }.ToModel().Categories.Should().BeEmpty();
        }
    }
}
