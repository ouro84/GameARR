using System.Collections.Generic;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Download;
using NzbDrone.Core.Download.TrackedDownloads;
using NzbDrone.Core.History;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.Download.TrackedDownloads
{
    [TestFixture]
    public class TrackedDownloadAlreadyImportedFixture : CoreTest<TrackedDownloadAlreadyImported>
    {
        private List<Content> _contents;
        private TrackedDownload _trackedDownload;
        private List<ContentHistory> _historyItems;

        [SetUp]
        public void Setup()
        {
            _contents = new List<Content>();

            var remoteContent = Builder<RemoteContent>.CreateNew()
                                                      .With(r => r.Contents = _contents)
                                                      .Build();

            var downloadItem = Builder<DownloadClientItem>.CreateNew()
                                                         .Build();

            _trackedDownload = Builder<TrackedDownload>.CreateNew()
                                                       .With(t => t.RemoteContent = remoteContent)
                                                       .With(t => t.DownloadItem = downloadItem)
                                                       .Build();

            _historyItems = new List<ContentHistory>();
        }

        public void GivenContents(int count)
        {
            _contents.AddRange(Builder<Content>.CreateListOfSize(count)
                                               .BuildList());
        }

        public void GivenHistoryForContent(Content content, params ContentHistoryEventType[] eventTypes)
        {
            foreach (var eventType in eventTypes)
            {
                _historyItems.Add(
                    Builder<ContentHistory>.CreateNew()
                                            .With(h => h.ContentId = content.Id)
                                            .With(h => h.EventType = eventType)
                                            .Build());
            }
        }

        [Test]
        public void should_return_false_if_there_is_no_history()
        {
            GivenContents(1);

            Subject.IsImported(_trackedDownload, _historyItems)
                   .Should()
                   .BeFalse();
        }

        [Test]
        public void should_return_false_if_single_content_download_is_not_imported()
        {
            GivenContents(1);

            GivenHistoryForContent(_contents[0], ContentHistoryEventType.Grabbed);

            Subject.IsImported(_trackedDownload, _historyItems)
                   .Should()
                   .BeFalse();
        }

        [Test]
        public void should_return_false_if_no_content_in_multi_content_download_is_imported()
        {
            GivenContents(2);

            GivenHistoryForContent(_contents[0], ContentHistoryEventType.Grabbed);
            GivenHistoryForContent(_contents[1], ContentHistoryEventType.Grabbed);

            Subject.IsImported(_trackedDownload, _historyItems)
                   .Should()
                   .BeFalse();
        }

        [Test]
        public void should_should_return_false_if_only_one_content_in_multi_content_download_is_imported()
        {
            GivenContents(2);

            GivenHistoryForContent(_contents[0], ContentHistoryEventType.DownloadFolderImported, ContentHistoryEventType.Grabbed);
            GivenHistoryForContent(_contents[1], ContentHistoryEventType.Grabbed);

            Subject.IsImported(_trackedDownload, _historyItems)
                   .Should()
                   .BeFalse();
        }

        [Test]
        public void should_return_true_if_single_content_download_is_imported()
        {
            GivenContents(1);

            GivenHistoryForContent(_contents[0], ContentHistoryEventType.DownloadFolderImported, ContentHistoryEventType.Grabbed);

            Subject.IsImported(_trackedDownload, _historyItems)
                   .Should()
                   .BeTrue();
        }

        [Test]
        public void should_return_true_if_multi_content_download_is_imported()
        {
            GivenContents(2);

            GivenHistoryForContent(_contents[0], ContentHistoryEventType.DownloadFolderImported, ContentHistoryEventType.Grabbed);
            GivenHistoryForContent(_contents[1], ContentHistoryEventType.DownloadFolderImported, ContentHistoryEventType.Grabbed);

            Subject.IsImported(_trackedDownload, _historyItems)
                   .Should()
                   .BeTrue();
        }
    }
}
