using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Platforms;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles
{
    public class UpgradeMediaFileServiceFixture : CoreTest<UpgradeMediaFileService>
    {
        private ContentFile _contentFile;
        private LocalContent _localContent;
        private string _folder;

        [SetUp]
        public void Setup()
        {
            _folder = @"C:\Test\pc".AsOsAgnostic();
            GivenPlatformFolders(_folder);

            _localContent = new LocalContent { Game = new Game() };
            _contentFile = new ContentFile { PlatformId = 1, RelativePath = "Hades (2020).exe" };

            Mocker.GetMock<IDiskProvider>()
                  .Setup(c => c.FileExists(It.IsAny<string>()))
                  .Returns(true);

            Mocker.GetMock<IDiskElementService>()
                  .Setup(c => c.CanRemove(It.IsAny<ContentFile>(), out It.Ref<string>.IsAny, null))
                  .Returns(true);

            Mocker.GetMock<IMoveContentFiles>()
                  .Setup(c => c.MoveContentFile(It.IsAny<ContentFile>(), _localContent, It.IsAny<IElementReplacement>()))
                  .Callback<ContentFile, LocalContent, IElementReplacement>((_, _, replacement) =>
                  {
                      replacement?.Remove();
                      replacement?.Confirm();
                  });
        }

        private void GivenSingleContentWithSingleContentFile()
        {
            _localContent.Contents = Builder<Content>.CreateListOfSize(1)
                                                     .All()
                                                     .With(e => e.ContentFileId = 1)
                                                     .With(e => e.ContentFile = new ContentFile
                                                                                {
                                                                                    Id = 1,
                                                                                    PlatformId = 1,
                                                                                    RelativePath = "one.exe",
                                                                                })
                                                     .Build()
                                                     .ToList();
        }

        private void GivenMultipleContentsWithSingleContentFile()
        {
            _localContent.Contents = Builder<Content>.CreateListOfSize(2)
                                                     .All()
                                                     .With(e => e.ContentFileId = 1)
                                                     .With(e => e.ContentFile = new ContentFile
                                                                                {
                                                                                    Id = 1,
                                                                                    PlatformId = 1,
                                                                                    RelativePath = "one.exe",
                                                                                })
                                                     .Build()
                                                     .ToList();
        }

        private void GivenMultipleContentsWithMultipleContentFiles()
        {
            _localContent.Contents = Builder<Content>.CreateListOfSize(2)
                                                     .TheFirst(1)
                                                     .With(e => e.ContentFile = new ContentFile
                                                                                {
                                                                                    Id = 1,
                                                                                    PlatformId = 1,
                                                                                    RelativePath = "one.exe",
                                                                                })
                                                     .TheNext(1)
                                                     .With(e => e.ContentFile = new ContentFile
                                                                                {
                                                                                    Id = 2,
                                                                                    PlatformId = 1,
                                                                                    RelativePath = "two.exe",
                                                                                })
                                                     .Build()
                                                     .ToList();
        }

        [Test]
        public void should_delete_single_content_file_once()
        {
            GivenSingleContentWithSingleContentFile();

            Subject.UpgradeContentFile(_contentFile, _localContent);

            Mocker.GetMock<IRecycleBinProvider>().Verify(v => v.Remove(It.IsAny<string>()), Times.Once());
        }

        [Test]
        public void should_delete_the_same_content_file_only_once()
        {
            GivenMultipleContentsWithSingleContentFile();

            Subject.UpgradeContentFile(_contentFile, _localContent);

            Mocker.GetMock<IRecycleBinProvider>().Verify(v => v.Remove(It.IsAny<string>()), Times.Once());
        }

        [Test]
        public void should_delete_multiple_different_content_files()
        {
            GivenMultipleContentsWithMultipleContentFiles();

            Subject.UpgradeContentFile(_contentFile, _localContent);

            Mocker.GetMock<IRecycleBinProvider>().Verify(v => v.Remove(It.IsAny<string>()), Times.Exactly(2));
        }

        [Test]
        public void should_delete_content_file_from_database()
        {
            GivenSingleContentWithSingleContentFile();

            Subject.UpgradeContentFile(_contentFile, _localContent);

            Mocker.GetMock<IMediaFileService>().Verify(v => v.Delete(It.IsAny<ContentFile>(), DeleteMediaFileReason.Upgrade), Times.Once());
        }

        [Test]
        public void should_delete_existing_file_fromdb_if_file_doesnt_exist()
        {
            GivenSingleContentWithSingleContentFile();

            Mocker.GetMock<IDiskProvider>()
                .Setup(c => c.FileExists(It.IsAny<string>()))
                .Returns(false);

            Subject.UpgradeContentFile(_contentFile, _localContent);

            Mocker.GetMock<IMediaFileService>().Verify(v => v.Delete(_localContent.Contents.Single().ContentFile, DeleteMediaFileReason.Upgrade), Times.Once());

            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_not_try_to_recyclebin_existing_file_if_file_doesnt_exist()
        {
            GivenSingleContentWithSingleContentFile();

            Mocker.GetMock<IDiskProvider>()
                .Setup(c => c.FileExists(It.IsAny<string>()))
                .Returns(false);

            Subject.UpgradeContentFile(_contentFile, _localContent);

            Mocker.GetMock<IRecycleBinProvider>().Verify(v => v.Remove(It.IsAny<string>()), Times.Never());

            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_return_old_content_file_in_oldFiles()
        {
            GivenSingleContentWithSingleContentFile();

            Subject.UpgradeContentFile(_contentFile, _localContent).OldFiles.Count.Should().Be(1);
        }

        [Test]
        public void should_return_old_content_files_in_oldFiles()
        {
            GivenMultipleContentsWithMultipleContentFiles();

            Subject.UpgradeContentFile(_contentFile, _localContent).OldFiles.Count.Should().Be(2);
        }

        [Test]
        public void should_throw_if_there_are_existing_content_files_and_the_platform_folder_is_missing()
        {
            GivenSingleContentWithSingleContentFile();

            Mocker.GetMock<IDiskProvider>()
                  .Setup(c => c.FolderExists(_folder))
                  .Returns(false);

            Assert.Throws<PlatformFolderException>(() => Subject.UpgradeContentFile(_contentFile, _localContent));

            Mocker.GetMock<IMediaFileService>().Verify(v => v.Delete(_localContent.Contents.Single().ContentFile, DeleteMediaFileReason.Upgrade), Times.Never());
        }

        [Test]
        public void should_import_if_existing_file_doesnt_exist_in_db()
        {
            _localContent.Contents = Builder<Content>.CreateListOfSize(1)
                                                     .All()
                                                     .With(e => e.ContentFileId = 1)
                                                     .With(e => e.ContentFile = new LazyLoaded<ContentFile>(null))
                                                     .Build()
                                                     .ToList();

            Subject.UpgradeContentFile(_contentFile, _localContent);

            Mocker.GetMock<IMediaFileService>().Verify(v => v.Delete(_localContent.Contents.Single().ContentFile, It.IsAny<DeleteMediaFileReason>()), Times.Never());
        }
    }
}
