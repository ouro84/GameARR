using System;
using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.History;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Test.Profiles.Preferences;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.DecisionEngineTests
{
    [TestFixture]
    public class AlreadyImportedSpecificationFixture : CoreTest<AlreadyImportedSpecification>
    {
        private const int FIRST_CONTENT_ID = 1;
        private const string TITLE = "Hollow.Knight.NSW-Sonarr";

        private Game _game;
        private ReleaseCriteria _grabbed;
        private ReleaseCriteria _imported;
        private RemoteContent _remoteContent;
        private List<ContentHistory> _history;

        [SetUp]
        public void Setup()
        {
            var singleContentList = new List<Content>
                                    {
                                        new Content
                                        {
                                            Id = FIRST_CONTENT_ID,
                                            PlatformId = 12,
                                            ContentNumber = 3,
                                            ContentFileId = 1
                                        }
                                    };

            _game = Builder<Game>.CreateNew()
                                     .Build();

            _grabbed = PreferenceProfileTestHelpers.GetCriteria(Language.English);
            _imported = PreferenceProfileTestHelpers.GetCriteria(Language.Spanish);

            _remoteContent = new RemoteContent
            {
                Game = _game,
                Platform = PreferenceProfileTestHelpers.GetPlatform(),
                ParsedContentInfo = new ParsedContentInfo { Criteria = _grabbed },
                Contents = singleContentList,
                Release = Builder<ReleaseInfo>.CreateNew()
                                              .Build()
            };

            _history = new List<ContentHistory>();

            Mocker.GetMock<IConfigService>()
                  .SetupGet(s => s.EnableCompletedDownloadHandling)
                  .Returns(true);

            Mocker.GetMock<IHistoryService>()
                  .Setup(s => s.FindByContentId(It.IsAny<int>()))
                  .Returns(_history);
        }

        private void GivenCdhDisabled()
        {
            Mocker.GetMock<IConfigService>()
                  .SetupGet(s => s.EnableCompletedDownloadHandling)
                  .Returns(false);
        }

        private void GivenHistoryItem(string downloadId, string sourceTitle, ReleaseCriteria criteria, ContentHistoryEventType eventType)
        {
            _history.Add(new ContentHistory
                         {
                             DownloadId = downloadId,
                             SourceTitle = sourceTitle,
                             Criteria = criteria,
                             Date = DateTime.UtcNow,
                             EventType = eventType
                         });
        }

        [Test]
        public void should_be_accepted_if_CDH_is_disabled()
        {
            GivenCdhDisabled();

            Subject.IsSatisfiedBy(_remoteContent, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_accepted_if_content_does_not_have_a_file()
        {
            _remoteContent.Contents.First().ContentFileId = 0;

            Subject.IsSatisfiedBy(_remoteContent, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_accepted_if_content_does_not_have_grabbed_event()
        {
            Subject.IsSatisfiedBy(_remoteContent, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_accepted_if_content_does_not_have_imported_event()
        {
            GivenHistoryItem(Guid.NewGuid().ToString().ToUpper(), TITLE, _grabbed, ContentHistoryEventType.Grabbed);

            Subject.IsSatisfiedBy(_remoteContent, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_accepted_if_grabbed_and_imported_criteria_are_the_same()
        {
            var downloadId = Guid.NewGuid().ToString().ToUpper();

            GivenHistoryItem(downloadId, TITLE, _grabbed, ContentHistoryEventType.Grabbed);
            GivenHistoryItem(downloadId, TITLE, _grabbed, ContentHistoryEventType.DownloadFolderImported);

            Subject.IsSatisfiedBy(_remoteContent, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_accepted_if_grabbed_download_id_and_release_torrent_hash_is_unknown()
        {
            var downloadId = Guid.NewGuid().ToString().ToUpper();

            GivenHistoryItem(downloadId, TITLE, _grabbed, ContentHistoryEventType.Grabbed);
            GivenHistoryItem(downloadId, TITLE, _imported, ContentHistoryEventType.DownloadFolderImported);

            _remoteContent.Release = Builder<TorrentInfo>.CreateNew()
                                                         .With(t => t.DownloadProtocol = DownloadProtocol.Torrent)
                                                         .With(t => t.InfoHash = null)
                                                         .Build();

            Subject.IsSatisfiedBy(_remoteContent, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_accepted_if_grabbed_download_does_not_have_an_id()
        {
            var downloadId = Guid.NewGuid().ToString().ToUpper();

            GivenHistoryItem(null, TITLE, _grabbed, ContentHistoryEventType.Grabbed);
            GivenHistoryItem(downloadId, TITLE, _imported, ContentHistoryEventType.DownloadFolderImported);

            _remoteContent.Release = Builder<TorrentInfo>.CreateNew()
                                                         .With(t => t.DownloadProtocol = DownloadProtocol.Torrent)
                                                         .With(t => t.InfoHash = downloadId)
                                                         .Build();

            Subject.IsSatisfiedBy(_remoteContent, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_rejected_if_grabbed_download_id_matches_release_torrent_hash()
        {
            var downloadId = Guid.NewGuid().ToString().ToUpper();

            GivenHistoryItem(downloadId, TITLE, _grabbed, ContentHistoryEventType.Grabbed);
            GivenHistoryItem(downloadId, TITLE, _imported, ContentHistoryEventType.DownloadFolderImported);

            _remoteContent.Release = Builder<TorrentInfo>.CreateNew()
                                                         .With(t => t.DownloadProtocol = DownloadProtocol.Torrent)
                                                         .With(t => t.InfoHash = downloadId)
                                                         .Build();

            Subject.IsSatisfiedBy(_remoteContent, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_be_rejected_if_release_title_matches_grabbed_event_source_title()
        {
            var downloadId = Guid.NewGuid().ToString().ToUpper();

            GivenHistoryItem(downloadId, TITLE, _grabbed, ContentHistoryEventType.Grabbed);
            GivenHistoryItem(downloadId, TITLE, _imported, ContentHistoryEventType.DownloadFolderImported);

            _remoteContent.Release = Builder<TorrentInfo>.CreateNew()
                                                         .With(t => t.DownloadProtocol = DownloadProtocol.Torrent)
                                                         .With(t => t.InfoHash = downloadId)
                                                         .Build();

            Subject.IsSatisfiedBy(_remoteContent, new()).Accepted.Should().BeFalse();
        }
    }
}
