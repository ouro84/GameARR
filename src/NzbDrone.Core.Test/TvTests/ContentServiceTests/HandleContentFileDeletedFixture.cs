using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.TvTests.ContentServiceTests
{
    [TestFixture]
    public class HandleContentFileDeletedFixture : CoreTest<ContentService>
    {
        private Game _game;
        private ContentFile _contentFile;
        private List<Content> _contents;

        [SetUp]
        public void Setup()
        {
            _game = Builder<Game>
                .CreateNew()
                .Build();

            _contentFile = Builder<ContentFile>
                .CreateNew()
                .With(e => e.GameId = _game.Id)
                .Build();
        }

        private void GivenSingleContentFile()
        {
            _contents = Builder<Content>
                .CreateListOfSize(1)
                .All()
                .With(e => e.GameId = _game.Id)
                .With(e => e.Monitored = true)
                .Build()
                .ToList();

            Mocker.GetMock<IContentRepository>()
                  .Setup(s => s.GetContentByFileId(_contentFile.Id))
                  .Returns(_contents);
        }

        private void GivenMultiContentFile()
        {
            _contents = Builder<Content>
                .CreateListOfSize(2)
                .All()
                .With(e => e.GameId = _game.Id)
                .With(e => e.Monitored = true)
                .Build()
                .ToList();

            Mocker.GetMock<IContentRepository>()
                  .Setup(s => s.GetContentByFileId(_contentFile.Id))
                  .Returns(_contents);
        }

        [Test]
        public void should_set_ContentFileId_to_zero()
        {
            GivenSingleContentFile();

            Subject.Handle(new ContentFileDeletedEvent(_contentFile, DeleteMediaFileReason.MissingFromDisk));

            Mocker.GetMock<IContentRepository>()
                .Verify(v => v.ClearFileId(It.IsAny<Content>(), It.IsAny<bool>()), Times.Once());
        }

        [Test]
        public void should_update_each_content_for_file()
        {
            GivenMultiContentFile();

            Subject.Handle(new ContentFileDeletedEvent(_contentFile, DeleteMediaFileReason.MissingFromDisk));

            Mocker.GetMock<IContentRepository>()
                .Verify(v => v.ClearFileId(It.IsAny<Content>(), It.IsAny<bool>()), Times.Exactly(2));
        }

        [Test]
        public void should_set_monitored_to_false_if_autoUnmonitor_is_true_and_is_not_for_an_upgrade()
        {
            GivenSingleContentFile();

            Mocker.GetMock<IConfigService>()
                  .SetupGet(s => s.AutoUnmonitorPreviouslyDownloadedContents)
                  .Returns(true);

            Subject.Handle(new ContentFileDeletedEvent(_contentFile, DeleteMediaFileReason.MissingFromDisk));
            Subject.HandleAsync(new GameScannedEvent(_game));

            Mocker.GetMock<IContentRepository>()
                .Verify(v => v.SetMonitored(It.IsAny<IEnumerable<int>>(), false), Times.Once());
        }

        [Test]
        public void should_leave_monitored_if_autoUnmonitor_is_true_and_missing_content_is_replaced()
        {
            GivenSingleContentFile();

            var newContentFile = _contentFile.JsonClone();
            newContentFile.Id = 123;
            newContentFile.Contents = new LazyLoaded<List<Content>>(_contents);

            Mocker.GetMock<IConfigService>()
                .SetupGet(s => s.AutoUnmonitorPreviouslyDownloadedContents)
                .Returns(true);

            Subject.Handle(new ContentFileDeletedEvent(_contentFile, DeleteMediaFileReason.MissingFromDisk));
            Subject.Handle(new ContentFileAddedEvent(newContentFile));
            Subject.HandleAsync(new GameScannedEvent(_game));

            Mocker.GetMock<IContentRepository>()
                .Verify(v => v.SetMonitored(It.IsAny<IEnumerable<int>>(), false), Times.Never());
        }

        [Test]
        public void should_leave_monitored_to_true_if_autoUnmonitor_is_false()
        {
            GivenSingleContentFile();

            Mocker.GetMock<IConfigService>()
                  .SetupGet(s => s.AutoUnmonitorPreviouslyDownloadedContents)
                  .Returns(false);

            Subject.Handle(new ContentFileDeletedEvent(_contentFile, DeleteMediaFileReason.Upgrade));

            Mocker.GetMock<IContentRepository>()
                .Verify(v => v.ClearFileId(It.IsAny<Content>(), false), Times.Once());
        }

        [Test]
        public void should_leave_monitored_to_true_if_autoUnmonitor_is_true_and_is_for_an_upgrade()
        {
            GivenSingleContentFile();

            Mocker.GetMock<IConfigService>()
                  .SetupGet(s => s.AutoUnmonitorPreviouslyDownloadedContents)
                  .Returns(true);

            Subject.Handle(new ContentFileDeletedEvent(_contentFile, DeleteMediaFileReason.Upgrade));

            Mocker.GetMock<IContentRepository>()
                .Verify(v => v.ClearFileId(It.IsAny<Content>(), false), Times.Once());
        }

        [Test]
        public void should_leave_monitored_to_true_if_autoUnmonitor_is_true_and_is_for_manual_override()
        {
            GivenSingleContentFile();

            Mocker.GetMock<IConfigService>()
                  .SetupGet(s => s.AutoUnmonitorPreviouslyDownloadedContents)
                  .Returns(true);

            Subject.Handle(new ContentFileDeletedEvent(_contentFile, DeleteMediaFileReason.ManualOverride));

            Mocker.GetMock<IContentRepository>()
                  .Verify(v => v.ClearFileId(It.IsAny<Content>(), false), Times.Once());
        }
    }
}
