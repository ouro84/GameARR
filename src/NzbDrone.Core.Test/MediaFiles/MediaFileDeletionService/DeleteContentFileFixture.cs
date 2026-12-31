using System.IO;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.Exceptions;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.MediaFileDeletionService
{
    [TestFixture]
    public class DeleteContentFileFixture : CoreTest<Core.MediaFiles.MediaFileDeletionService>
    {
        private ContentFile _contentFile;

        [SetUp]
        public void Setup()
        {
            var folder = @"C:\Test\pc".AsOsAgnostic();

            GivenPlatformFolders(folder);

            _contentFile = new ContentFile { Id = 1, PlatformId = 1, RelativePath = "Hades (2020).exe", Path = Path.Combine(folder, "Hades (2020).exe") };

            Mocker.GetMock<IDiskElementService>()
                  .Setup(s => s.CanRemove(_contentFile, out It.Ref<string>.IsAny, null))
                  .Returns(true);
        }

        [Test]
        public void should_delete_from_db_if_content_file_does_not_exist()
        {
            Subject.DeleteContentFile(_contentFile);

            Mocker.GetMock<IMediaFileService>().Verify(v => v.Delete(_contentFile, DeleteMediaFileReason.Manual), Times.Once());
            Mocker.GetMock<IRecycleBinProvider>().Verify(v => v.Delete(_contentFile.Path), Times.Never());
        }

        [Test]
        public void should_delete_from_disk_and_db_if_content_file_exists()
        {
            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FileExists(_contentFile.Path))
                  .Returns(true);

            Subject.DeleteContentFile(_contentFile);

            Mocker.GetMock<IRecycleBinProvider>().Verify(v => v.Delete(_contentFile.Path), Times.Once());
            Mocker.GetMock<IMediaFileService>().Verify(v => v.Delete(_contentFile, DeleteMediaFileReason.Manual), Times.Once());
        }

        [Test]
        public void should_handle_error_deleting_content_file()
        {
            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FileExists(_contentFile.Path))
                  .Returns(true);

            Mocker.GetMock<IRecycleBinProvider>()
                  .Setup(s => s.Delete(_contentFile.Path))
                  .Throws(new IOException());

            Assert.Throws<NzbDroneClientException>(() => Subject.DeleteContentFile(_contentFile));

            ExceptionVerification.ExpectedErrors(1);
            Mocker.GetMock<IRecycleBinProvider>().Verify(v => v.Delete(_contentFile.Path), Times.Once());
            Mocker.GetMock<IMediaFileService>().Verify(v => v.Delete(_contentFile, DeleteMediaFileReason.Manual), Times.Never());
        }
    }
}
