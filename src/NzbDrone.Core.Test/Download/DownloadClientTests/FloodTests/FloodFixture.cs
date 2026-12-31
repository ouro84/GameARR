using System.Collections.Generic;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Download;
using NzbDrone.Core.Download.Clients.Flood;
using NzbDrone.Core.Download.Clients.Flood.Models;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.Test.Download.DownloadClientTests.FloodTests
{
    [TestFixture]
    public class FloodFixture : DownloadClientFixtureBase<Flood>
    {
        private IEnumerable<string> _tags;

        [SetUp]
        public void Setup()
        {
            Subject.Definition = new DownloadClientDefinition
            {
                Settings = new FloodSettings
                {
                    Tags = [],
                    AdditionalTags = [(int)AdditionalTags.Regions, (int)AdditionalTags.Formats]
                }
            };

            Mocker.GetMock<IFloodProxy>()
                  .Setup(s => s.AddTorrentByUrl(It.IsAny<string>(), It.IsAny<IEnumerable<string>>(), It.IsAny<FloodSettings>()))
                  .Callback<string, IEnumerable<string>, FloodSettings>((_, tags, _) => _tags = tags);
        }

        private async Task Download(ReleaseCriteria criteria)
        {
            var remoteContent = CreateRemoteContent();

            remoteContent.ParsedContentInfo.Criteria = criteria;
            remoteContent.Release = new TorrentInfo
            {
                Title = _title,
                MagnetUrl = "magnet:?xt=urn:btih:755248817d32b00cc853e633ecdc48e4c21bff15&dn=Game.Title"
            };

            await Subject.Download(remoteContent, CreateIndexer());
        }

        [Test]
        public async Task should_tag_a_download_with_its_regions_and_formats()
        {
            await Download(new ReleaseCriteria { Regions = [Region.Usa], Formats = ["ISO"] });

            _tags.Should().BeEquivalentTo("USA", "ISO");
        }

        [Test]
        public async Task should_add_no_tag_when_the_release_names_no_criterion()
        {
            await Download(new ReleaseCriteria());

            _tags.Should().BeEmpty();
        }
    }
}
