using System.Collections.Generic;
using System.IO;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Download;
using NzbDrone.Core.History;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.HistoryTests
{
    public class HistoryServiceFixture : CoreTest<HistoryService>
    {
        [Test]
        public void should_use_file_name_for_source_title_if_scene_name_is_null()
        {
            GivenPlatformFolders(@"C:\Games\pc".AsOsAgnostic());

            var game = Builder<Game>.CreateNew().Build();
            var contents = Builder<Content>.CreateListOfSize(1).Build().ToList();
            var contentFile = Builder<ContentFile>.CreateNew()
                                                  .With(f => f.SceneName = null)
                                                  .Build();

            var localContent = new LocalContent
                               {
                                   Game = game,
                                   Contents = contents,
                                   Path = @"C:\Test\Unsorted\Game.Title.mkv"
                               };

            var downloadClientItem = new DownloadClientItem
                                     {
                                         DownloadClientInfo = new DownloadClientItemClientInfo
                                         {
                                             Protocol = DownloadProtocol.Usenet,
                                             Id = 1,
                                             Name = "sab"
                                         },
                                         DownloadId = "abcd"
                                     };

            Subject.Handle(new ContentImportedEvent(localContent, contentFile, new List<DeletedContentFile>(), true, downloadClientItem));

            Mocker.GetMock<IHistoryRepository>()
                .Verify(v => v.Insert(It.Is<ContentHistory>(h => h.SourceTitle == Path.GetFileNameWithoutExtension(localContent.Path))));
        }

        [Test]
        public void should_keep_the_criteria_of_a_grabbed_release()
        {
            var parsed = GameReleaseParser.Parse("[PS2] Silent Hill 2 [EU-MULTI] ISO");
            var remoteContent = new RemoteContent
            {
                ParsedContentInfo = parsed,
                Release = new ReleaseInfo { Title = parsed.ReleaseTitle },
                Contents = [new Content { Id = 1 }]
            };

            Subject.Handle(new ContentGrabbedEvent(remoteContent));

            Mocker.GetMock<IHistoryRepository>()
                .Verify(v => v.Insert(It.Is<ContentHistory>(h => h.Criteria == parsed.Criteria)));
        }

        [Test]
        public void should_keep_the_criteria_of_a_failed_download()
        {
            var criteria = new ReleaseCriteria { Regions = [Region.Europe] };

            Subject.Handle(new DownloadFailedEvent { ContentIds = [1], Criteria = criteria });

            Mocker.GetMock<IHistoryRepository>()
                .Verify(v => v.Insert(It.Is<ContentHistory>(h => h.Criteria == criteria)));
        }

        private static ContentHistory GivenGrab(string downloadId, ReleaseCriteria criteria)
        {
            return new ContentHistory { EventType = ContentHistoryEventType.Grabbed, ContentId = 1, DownloadId = downloadId, Criteria = criteria };
        }

        private string FindDownloadId(ReleaseCriteria importedCriteria, params ContentHistory[] history)
        {
            Mocker.GetMock<IHistoryRepository>().Setup(s => s.FindDownloadHistory(12)).Returns(history.ToList());

            var localContent = new LocalContent { Game = new Game { Id = 12 }, Contents = [new Content { Id = 1 }] };
            var contentFile = new ContentFile { Path = "file.iso", Criteria = importedCriteria };

            return Subject.FindDownloadId(new ContentImportedEvent(localContent, contentFile, new List<DeletedContentFile>(), true, null));
        }

        [Test]
        public void should_find_the_download_of_an_import_without_download_id()
        {
            var europe = new ReleaseCriteria { Regions = [Region.Europe] };

            FindDownloadId(europe, GivenGrab("abcd", europe)).Should().Be("abcd");
        }

        [Test]
        public void should_find_the_download_when_the_criteria_of_the_file_are_unknown()
        {
            FindDownloadId(null, GivenGrab("abcd", new ReleaseCriteria { Regions = [Region.Europe] })).Should().Be("abcd");
        }

        [Test]
        public void should_not_take_the_download_of_a_release_from_another_region()
        {
            var europe = new ReleaseCriteria { Regions = [Region.Europe] };
            var usa = new ReleaseCriteria { Regions = [Region.Usa] };

            FindDownloadId(usa, GivenGrab("abcd", europe)).Should().BeNull();
            FindDownloadId(usa, GivenGrab("abcd", europe), GivenGrab("efgh", usa)).Should().Be("efgh");
        }

        [Test]
        public void should_not_choose_between_two_downloads_that_can_both_be_the_import()
        {
            var french = new ReleaseCriteria { Languages = [Language.French] };

            FindDownloadId(french, GivenGrab("abcd", french), GivenGrab("efgh", new ReleaseCriteria())).Should().BeNull();
        }
    }
}
