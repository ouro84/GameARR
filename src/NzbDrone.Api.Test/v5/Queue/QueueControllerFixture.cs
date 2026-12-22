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
                      GivenQueueItem(1, "Beta", 1),
                      GivenQueueItem(2, "Gamma", 2),
                      GivenQueueItem(3, "Alpha", 3)
                  ]);

            Mocker.GetMock<IPendingReleaseService>()
                  .Setup(s => s.GetPendingQueue())
                  .Returns([]);
        }

        private static NzbDrone.Core.Queue.Queue GivenQueueItem(int id, string sortTitle, int size)
        {
            return new NzbDrone.Core.Queue.Queue
            {
                Id = id,
                Series = new Game { Id = id, SortTitle = sortTitle },
                Episodes = [],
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
        public void should_filter_by_game()
        {
            GetQueueIds("games.sortTitle", [1, 3]).Should().Equal(3, 1);
        }
    }
}
