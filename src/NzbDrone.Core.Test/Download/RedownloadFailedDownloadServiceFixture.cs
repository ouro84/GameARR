using System.Collections.Generic;
using System.Linq;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Download;
using NzbDrone.Core.IndexerSearch;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.Download
{
    [TestFixture]
    public class RedownloadFailedDownloadServiceFixture : CoreTest<RedownloadFailedDownloadService>
    {
        private List<Content> _contents;

        [SetUp]
        public void Setup()
        {
            _contents = Enumerable.Range(1, 3)
                .SelectMany(s => Enumerable.Range(1, 2).Select(e => new Content { Id = (s * 10) + e, GameId = 1, PlatformId = s, ContentNumber = e }))
                .ToList();

            Mocker.GetMock<IConfigService>()
                  .SetupGet(s => s.AutoRedownloadFailed)
                  .Returns(true);

            Mocker.GetMock<IContentService>()
                  .Setup(s => s.GetContents(It.IsAny<IEnumerable<int>>()))
                  .Returns<IEnumerable<int>>(ids => _contents.Where(e => ids.Contains(e.Id)).ToList());

            Mocker.GetMock<IContentService>()
                  .Setup(s => s.GetContentsByPort(1, It.IsAny<int>()))
                  .Returns<int, int>((_, platformId) => _contents.Where(e => e.PlatformId == platformId).ToList());
        }

        private void GivenFailedDownload(IEnumerable<Content> contents)
        {
            Subject.Handle(new DownloadFailedEvent
            {
                GameId = 1,
                ContentIds = contents.Select(e => e.Id).ToList()
            });
        }

        private void VerifySeasonSearch(int platformId)
        {
            Mocker.GetMock<IManageCommandQueue>()
                  .Verify(v => v.Push(It.Is<SeasonSearchCommand>(c => c.SeriesId == 1 && c.SeasonNumber == platformId), It.IsAny<CommandPriority>(), It.IsAny<CommandTrigger>()), Times.Once());
        }

        private void VerifyEpisodeSearch(IEnumerable<Content> contents)
        {
            var contentIds = contents.Select(e => e.Id).ToList();

            Mocker.GetMock<IManageCommandQueue>()
                  .Verify(v => v.Push(It.Is<EpisodeSearchCommand>(c => c.EpisodeIds.SequenceEqual(contentIds)), It.IsAny<CommandPriority>(), It.IsAny<CommandTrigger>()), Times.Once());
        }

        private void VerifyNoSeasonSearch()
        {
            Mocker.GetMock<IManageCommandQueue>()
                  .Verify(v => v.Push(It.IsAny<SeasonSearchCommand>(), It.IsAny<CommandPriority>(), It.IsAny<CommandTrigger>()), Times.Never());
        }

        private void VerifyNoEpisodeSearch()
        {
            Mocker.GetMock<IManageCommandQueue>()
                  .Verify(v => v.Push(It.IsAny<EpisodeSearchCommand>(), It.IsAny<CommandPriority>(), It.IsAny<CommandTrigger>()), Times.Never());
        }

        [Test]
        public void should_not_search_if_auto_redownload_is_disabled()
        {
            Mocker.GetMock<IConfigService>()
                  .SetupGet(s => s.AutoRedownloadFailed)
                  .Returns(false);

            GivenFailedDownload(_contents);

            VerifyNoSeasonSearch();
            VerifyNoEpisodeSearch();
        }

        [Test]
        public void should_search_for_content_if_download_contained_one_content()
        {
            var contents = _contents.Take(1).ToList();

            GivenFailedDownload(contents);

            VerifyEpisodeSearch(contents);
            VerifyNoSeasonSearch();
        }

        [Test]
        public void should_search_for_port_if_download_contained_entire_port()
        {
            GivenFailedDownload(_contents.Where(e => e.PlatformId == 2));

            VerifySeasonSearch(2);
            VerifyNoEpisodeSearch();
        }

        [Test]
        public void should_search_for_contents_if_download_contained_part_of_a_port()
        {
            _contents.Add(new Content { Id = 13, GameId = 1, PlatformId = 1, ContentNumber = 3 });

            var contents = _contents.Where(e => e.PlatformId == 1).Take(2).ToList();

            GivenFailedDownload(contents);

            VerifyEpisodeSearch(contents);
            VerifyNoSeasonSearch();
        }

        [Test]
        public void should_search_for_each_port_if_download_contained_multiple_entire_ports()
        {
            GivenFailedDownload(_contents);

            VerifySeasonSearch(1);
            VerifySeasonSearch(2);
            VerifySeasonSearch(3);
            VerifyNoEpisodeSearch();
        }

        [Test]
        public void should_search_for_contents_of_partial_ports_in_multi_port_download()
        {
            var partialPortContent = _contents.Single(e => e.PlatformId == 3 && e.ContentNumber == 1);
            var contents = _contents.Where(e => e.PlatformId < 3).Append(partialPortContent).ToList();

            GivenFailedDownload(contents);

            VerifySeasonSearch(1);
            VerifySeasonSearch(2);
            VerifyEpisodeSearch([partialPortContent]);
        }
    }
}
