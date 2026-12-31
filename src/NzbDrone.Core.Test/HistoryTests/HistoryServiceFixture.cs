using System.Collections.Generic;
using System.IO;
using System.Linq;
using FizzWare.NBuilder;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Download;
using NzbDrone.Core.History;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Test.Qualities;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.HistoryTests
{
    public class HistoryServiceFixture : CoreTest<HistoryService>
    {
        private QualityProfile _profile;
        private QualityProfile _profileCustom;

        [SetUp]
        public void Setup()
        {
            _profile = new QualityProfile
                {
                    Cutoff = Quality.WEBDL720p.Id,
                    Items = QualityFixture.GetDefaultQualities(),
                };

            _profileCustom = new QualityProfile
                {
                    Cutoff = Quality.WEBDL720p.Id,
                    Items = QualityFixture.GetDefaultQualities(Quality.DVD),
                };
        }

        [Test]
        public void should_use_file_name_for_source_title_if_scene_name_is_null()
        {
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
    }
}
