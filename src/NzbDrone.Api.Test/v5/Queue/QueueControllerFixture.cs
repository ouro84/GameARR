using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Download.Pending;
using NzbDrone.Core.Queue;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;
using Sonarr.Api.V5.Queue;
using Sonarr.Http;

namespace NzbDrone.Api.Test.v5.Queue
{
    [TestFixture]
    public class QueueControllerFixture : TestBase<QueueController>
    {
        [SetUp]
        public void Setup()
        {
            Mocker.GetMock<IQueueService>()
                  .Setup(s => s.GetQueue())
                  .Returns(
                  [
                      GivenQueueItem(1, "Beta", 1, GivenContent(3, "Beta", 3)),
                      GivenQueueItem(2, "Gamma", 2, GivenContent(1, "Alpha", 2)),
                      GivenQueueItem(3, "Alpha", 3, GivenContent(2, "Gamma", 1))
                  ]);

            Mocker.GetMock<IPendingReleaseService>()
                  .Setup(s => s.GetPendingQueue())
                  .Returns([]);
        }

        private static Content GivenContent(int contentNumber, string title, int releaseDay)
        {
            return new Content
            {
                PlatformId = 1,
                ContentNumber = contentNumber,
                Title = title,
                ReleaseDate = new DateTime(2026, 1, releaseDay, 0, 0, 0, DateTimeKind.Utc)
            };
        }

        private static NzbDrone.Core.Queue.Queue GivenQueueItem(int id, string sortTitle, int size, Content content)
        {
            return new NzbDrone.Core.Queue.Queue
            {
                Id = id,
                Series = new Game { Id = id, SortTitle = sortTitle },
                Episodes = [content],
                Size = size,
                SizeLeft = size
            };
        }

        private List<int> GetQueueIds(string sortKey, int[] gameIds = null)
        {
            var paging = new PagingRequestResource
            {
                SortKey = sortKey,
                SortDirection = SortDirection.Ascending
            };

            return Subject.GetQueue(paging, gameIds: gameIds).Value.Records.Select(r => r.Id).ToList();
        }

        [Test]
        public void should_sort_by_game_title()
        {
            GetQueueIds("games.sortTitle").Should().Equal(3, 1, 2);
        }

        [Test]
        public void should_sort_by_content_number()
        {
            GetQueueIds("contents.contentNumber").Should().Equal(2, 3, 1);
        }

        [Test]
        public void should_sort_by_content_release_date()
        {
            GetQueueIds("contents.releaseDate").Should().Equal(3, 2, 1);
        }

        [Test]
        public void should_sort_by_content_title()
        {
            GetQueueIds("contents.title").Should().Equal(2, 1, 3);
        }

        [Test]
        public void should_filter_by_game()
        {
            GetQueueIds("games.sortTitle", [1, 3]).Should().Equal(3, 1);
        }
    }
}
