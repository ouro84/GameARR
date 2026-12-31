using System.Collections.Generic;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Platforms;
using NzbDrone.Core.Profiles;
using NzbDrone.Core.Profiles.Preferences;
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
                Contents =
                [
                    new Content { Id = 1, PlatformId = 1, ContentFileId = 1 },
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
        public void should_expose_the_criteria_and_the_score_of_the_platform_profile()
        {
            var customFormat = new CustomFormat("Repack") { Id = 1 };
            var criteria = new ReleaseCriteria { Languages = [Language.French] };

            var queue = new NzbDrone.Core.Queue.Queue
            {
                RemoteContent = new RemoteContent
                {
                    CustomFormats = [customFormat],
                    ParsedContentInfo = new ParsedContentInfo { Criteria = criteria },
                    Platform = new Platform
                    {
                        PreferenceProfile = new PreferenceProfile { CustomFormatItems = [new ProfileFormatItem { Format = customFormat, Score = 5 }] }
                    }
                }
            };

            var resource = queue.ToResource(false, false);

            resource.Criteria.Should().Be(criteria);
            resource.CustomFormatScore.Should().Be(5);
        }

        [Test]
        public void should_return_empty_ports_when_queue_item_has_no_contents()
        {
            var queue = new NzbDrone.Core.Queue.Queue
            {
                Contents = []
            };

            var resource = queue.ToResource(false, false);

            resource.Ports.Should().BeEmpty();
        }
    }
}
