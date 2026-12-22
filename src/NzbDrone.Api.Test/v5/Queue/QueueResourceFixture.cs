using System.Collections.Generic;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Tv;
using Sonarr.Api.V5.Queue;

namespace NzbDrone.Api.Test.v5.Queue
{
    [TestFixture]
    public class QueueResourceFixture
    {
        [Test]
        public void should_group_contents_by_port()
        {
            var queue = new NzbDrone.Core.Queue.Queue
            {
                Episodes =
                [
                    new Content { Id = 1, PlatformId = 1, EpisodeFileId = 1 },
                    new Content { Id = 2, PlatformId = 1 },
                    new Content { Id = 3, PlatformId = 2 }
                ]
            };

            var resource = queue.ToResource(false, false);

            resource.Ports.Should().BeEquivalentTo(new List<QueuePortResource>
            {
                new() { PlatformId = 1, ContentCount = 2, ContentsWithFilesCount = 1 },
                new() { PlatformId = 2, ContentCount = 1, ContentsWithFilesCount = 0 }
            });
        }

        [Test]
        public void should_return_empty_ports_when_queue_item_has_no_contents()
        {
            var queue = new NzbDrone.Core.Queue.Queue
            {
                Episodes = []
            };

            var resource = queue.ToResource(false, false);

            resource.Ports.Should().BeEmpty();
        }
    }
}
