using System.Collections.Generic;
using FizzWare.NBuilder;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.Download;
using NzbDrone.Core.Download.TrackedDownloads;
using NzbDrone.Core.RootFolders;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.Download
{
    [TestFixture]
    public class DownloadRemovalServiceFixture : CoreTest<DownloadRemovalService>
    {
        private Mock<IDownloadClient> _downloadClient;

        [SetUp]
        public void Setup()
        {
            _downloadClient = new Mock<IDownloadClient>();
            _downloadClient.SetupGet(s => s.Definition).Returns(new DownloadClientDefinition { Name = "Client", RemoveCompletedDownloads = true });

            Mocker.GetMock<IRootFolderService>()
                  .Setup(s => s.All())
                  .Returns([new RootFolder { Path = @"C:\Games".AsOsAgnostic() }]);

            Mocker.GetMock<IGameService>()
                  .Setup(s => s.GetAllGamePaths())
                  .Returns(new Dictionary<int, string>
                  {
                      { 1, @"C:\Games\Hades (2020)".AsOsAgnostic() },
                      { 2, @"D:\Elsewhere\Celeste (2018)".AsOsAgnostic() }
                  });
        }

        private static DownloadClientItem GivenItem(string path)
        {
            return new DownloadClientItem
            {
                Title = "Hades-GOG",
                OutputPath = new OsPath(path),
                CanBeRemoved = true,
                Status = DownloadItemStatus.Completed,
                DownloadClientInfo = new DownloadClientItemClientInfo { Name = "Client" }
            };
        }

        [TestCase(@"C:\Downloads\Hades-GOG")]
        [TestCase(@"C:\Games\Hades (2020) GOG")]
        [TestCase(@"C:\Games\downloads\Hades-GOG")]
        public void should_remove_a_download_with_its_data(string path)
        {
            var item = GivenItem(path.AsOsAgnostic());

            Subject.Remove(_downloadClient.Object, item);

            _downloadClient.Verify(v => v.RemoveItem(item, true), Times.Once());
        }

        [Test]
        public void should_remove_a_download_without_output_path()
        {
            var item = GivenItem(null);

            Subject.Remove(_downloadClient.Object, item);

            _downloadClient.Verify(v => v.RemoveItem(item, true), Times.Once());
        }

        [TestCase(@"C:\Games")]
        [TestCase(@"C:\Games\")]
        [TestCase(@"C:\")]
        [TestCase(@"C:\Games\Hades (2020)")]
        [TestCase(@"C:\Games\Hades (2020)\Hades (2020).iso")]
        [TestCase(@"D:\Elsewhere")]
        [TestCase(@"D:\Elsewhere\Celeste (2018)")]
        public void should_never_remove_a_download_that_is_in_the_library(string path)
        {
            Assert.Throws<DownloadInLibraryException>(() => Subject.Remove(_downloadClient.Object, GivenItem(path.AsOsAgnostic())));

            _downloadClient.Verify(v => v.RemoveItem(It.IsAny<DownloadClientItem>(), It.IsAny<bool>()), Times.Never());
        }

        [TestCase(@"D:\Jeux\snes")]
        [TestCase(@"D:\Jeux\snes\")]
        [TestCase(@"D:\Jeux\snes\Chrono Trigger (1995).sfc")]
        [TestCase(@"D:\Jeux")]
        [TestCase(@"E:\")]
        [TestCase(@"E:\Hades-GOG")]
        public void should_never_remove_a_download_that_overlaps_a_platform_folder(string path)
        {
            GivenPlatformFolders(@"D:\Jeux\snes".AsOsAgnostic(), @"E:\".AsOsAgnostic());

            Assert.Throws<DownloadInLibraryException>(() => Subject.Remove(_downloadClient.Object, GivenItem(path.AsOsAgnostic())));

            _downloadClient.Verify(v => v.RemoveItem(It.IsAny<DownloadClientItem>(), It.IsAny<bool>()), Times.Never());
        }

        [TestCase(@"D:\Jeux\snes2")]
        [TestCase(@"D:\Jeux2\Hades-GOG")]
        public void should_remove_a_download_next_to_a_platform_folder(string path)
        {
            GivenPlatformFolders(@"D:\Jeux\snes".AsOsAgnostic());

            var item = GivenItem(path.AsOsAgnostic());

            Subject.Remove(_downloadClient.Object, item);

            _downloadClient.Verify(v => v.RemoveItem(item, true), Times.Once());
        }

        [Test]
        public void should_keep_an_imported_download_that_is_in_the_library()
        {
            Mocker.SetConstant<IDownloadRemovalService>(Subject);

            Mocker.GetMock<IProvideDownloadClient>()
                  .Setup(s => s.Get(It.IsAny<int>()))
                  .Returns(_downloadClient.Object);

            var trackedDownload = Builder<TrackedDownload>.CreateNew()
                                                          .With(t => t.DownloadItem = GivenItem(@"C:\Games\Hades (2020)".AsOsAgnostic()))
                                                          .Build();

            Mocker.Resolve<DownloadEventHub>().Handle(new DownloadCompletedEvent(trackedDownload, new Game(), [], [], null));

            _downloadClient.Verify(v => v.RemoveItem(It.IsAny<DownloadClientItem>(), It.IsAny<bool>()), Times.Never());
            Mocker.GetMock<ITrackedDownloadService>().Verify(v => v.StopTracking(It.IsAny<string>()), Times.Never());
            ExceptionVerification.ExpectedWarns(1);
        }
    }
}
