using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Core.Tv.Events;

namespace NzbDrone.Core.Test.TvTests.ContentServiceTests
{
    [TestFixture]
    public class SetMonitoredFixture : CoreTest<ContentService>
    {
        [Test]
        public void should_publish_event_with_distinct_game_ids_when_setting_multiple_contents()
        {
            var contents = Builder<Content>.CreateListOfSize(3)
                .TheFirst(2).With(e => e.GameId = 1)
                .TheLast(1).With(e => e.GameId = 2)
                .Build()
                .ToList();

            var ids = contents.Select(e => e.Id).ToList();

            Mocker.GetMock<IContentRepository>()
                  .Setup(s => s.Get(It.IsAny<IEnumerable<int>>()))
                  .Returns(contents);

            Subject.SetMonitored(ids, false);

            Mocker.GetMock<IContentRepository>()
                  .Verify(v => v.SetMonitored(It.Is<IEnumerable<int>>(i => i.SequenceEqual(ids)), false), Times.Once());

            Mocker.GetMock<IEventAggregator>()
                  .Verify(v => v.PublishEvent(It.Is<GameContentsMonitoredChangedEvent>(e => e.GameIds.OrderBy(i => i).SequenceEqual(new[] { 1, 2 }))), Times.Once());
        }

        [Test]
        public void should_publish_event_with_game_id_when_setting_single_content()
        {
            var content = Builder<Content>.CreateNew()
                .With(e => e.Id = 10)
                .With(e => e.GameId = 5)
                .Build();

            Mocker.GetMock<IContentRepository>()
                  .Setup(s => s.Get(10))
                  .Returns(content);

            Subject.SetContentMonitored(10, true);

            Mocker.GetMock<IEventAggregator>()
                  .Verify(v => v.PublishEvent(It.Is<GameContentsMonitoredChangedEvent>(e => e.GameIds.SequenceEqual(new[] { 5 }))), Times.Once());
        }
    }
}
