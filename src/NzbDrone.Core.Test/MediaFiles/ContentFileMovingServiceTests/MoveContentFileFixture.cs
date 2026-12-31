using System;
using System.Collections.Generic;
using System.IO;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Platforms;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.ContentFileMovingServiceTests
{
    [TestFixture]
    public class MoveContentFileFixture : CoreTest<ContentFileMovingService>
    {
        private ContentFile _contentFile;
        private LocalContent _localContent;

        [SetUp]
        public void Setup()
        {
            var folder = @"C:\Test\pc".AsOsAgnostic();

            GivenPlatformFolders(folder);
            Mocker.SetConstant<IElementLayoutService>(Mocker.Resolve<ElementLayoutService>());

            _contentFile = new ContentFile { Id = 1, PlatformId = 1, RelativePath = "File.exe" };
            _localContent = new LocalContent
            {
                Game = new Game { Id = 1, Title = "Hades" },
                Contents = [new Content { Id = 1, PlatformId = 1 }]
            };

            Mocker.GetMock<IBuildFileNames>()
                  .Setup(s => s.BuildFilePath(It.IsAny<Content>(), It.IsAny<Game>(), It.IsAny<ContentFile>(), It.IsAny<string>(), It.IsAny<NamingConfig>(), It.IsAny<List<CustomFormat>>()))
                  .Returns(Path.Combine(folder, "File Name.exe"));

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FileExists(It.IsAny<string>()))
                  .Returns(true);
        }

        [Test]
        public void should_catch_UnauthorizedAccessException_during_folder_inheritance()
        {
            WindowsOnly();

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.InheritFolderPermissions(It.IsAny<string>()))
                  .Throws<UnauthorizedAccessException>();

            Subject.MoveContentFile(_contentFile, _localContent);
        }

        [Test]
        public void should_catch_InvalidOperationException_during_folder_inheritance()
        {
            WindowsOnly();

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.InheritFolderPermissions(It.IsAny<string>()))
                  .Throws<InvalidOperationException>();

            Subject.MoveContentFile(_contentFile, _localContent);
        }

        [Test]
        public void should_write_nothing_when_the_disk_is_unplugged()
        {
            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FolderEmpty(It.IsAny<string>()))
                  .Returns(true);

            Mocker.GetMock<IMediaFileRepository>()
                  .Setup(s => s.GetFilesByPlatform(1))
                  .Returns([new ContentFile { Id = 2, PlatformId = 1, RelativePath = "Other.exe" }]);

            Assert.Throws<PlatformFolderException>(() => Subject.MoveContentFile(_contentFile, _localContent));

            Mocker.GetMock<IDiskElementTransferService>().VerifyNoOtherCalls();
        }
    }
}
