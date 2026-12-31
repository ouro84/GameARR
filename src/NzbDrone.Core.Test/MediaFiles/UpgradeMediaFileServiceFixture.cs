using System.IO;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.ContentImport;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles
{
    public class UpgradeMediaFileServiceFixture : CoreTest<UpgradeMediaFileService>
    {
        private ContentFile _contentFile;
        private LocalContent _localContent;

        [SetUp]
        public void Setup()
        {
            _localContent = new LocalContent();
            _localContent.Game = new Game
                                   {
                                       Path = @"C:\Test\TV\Game".AsOsAgnostic()
                                   };

            _contentFile = Builder<ContentFile>
                .CreateNew()
                .Build();

            Mocker.GetMock<IDiskProvider>()
                  .Setup(c => c.FolderExists(Directory.GetParent(_localContent.Game.Path).FullName))
                  .Returns(true);

            Mocker.GetMock<IDiskProvider>()
                  .Setup(c => c.FileExists(It.IsAny<string>()))
                  .Returns(true);

            Mocker.GetMock<IDiskProvider>()
                  .Setup(c => c.GetParentFolder(It.IsAny<string>()))
                  .Returns<string>(c => Path.GetDirectoryName(c));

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
                                                                                    RelativePath = @"Port 01\30.rock.s01e01.avi",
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
                                                                                    RelativePath = @"Port 01\30.rock.s01e01.avi",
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
                                                                                    RelativePath = @"Port 01\30.rock.s01e01.avi",
                                                                                })
                                                     .TheNext(1)
                                                     .With(e => e.ContentFile = new ContentFile
                                                                                {
                                                                                    Id = 2,
                                                                                    RelativePath = @"Port 01\30.rock.s01e02.avi",
                                                                                })
                                                     .Build()
                                                     .ToList();
        }

        [Test]
        public void should_delete_single_content_file_once()
        {
            GivenSingleContentWithSingleContentFile();

            Subject.UpgradeContentFile(_contentFile, _localContent);

            Mocker.GetMock<IRecycleBinProvider>().Verify(v => v.Remove(It.IsAny<string>(), It.IsAny<string>()), Times.Once());
        }

        [Test]
        public void should_delete_the_same_content_file_only_once()
        {
            GivenMultipleContentsWithSingleContentFile();

            Subject.UpgradeContentFile(_contentFile, _localContent);

            Mocker.GetMock<IRecycleBinProvider>().Verify(v => v.Remove(It.IsAny<string>(), It.IsAny<string>()), Times.Once());
        }

        [Test]
        public void should_delete_multiple_different_content_files()
        {
            GivenMultipleContentsWithMultipleContentFiles();

            Subject.UpgradeContentFile(_contentFile, _localContent);

            Mocker.GetMock<IRecycleBinProvider>().Verify(v => v.Remove(It.IsAny<string>(), It.IsAny<string>()), Times.Exactly(2));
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

            Mocker.GetMock<IRecycleBinProvider>().Verify(v => v.Remove(It.IsAny<string>(), It.IsAny<string>()), Times.Never());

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
        public void should_throw_if_there_are_existing_content_files_and_the_root_folder_is_missing()
        {
            GivenSingleContentWithSingleContentFile();

            Mocker.GetMock<IDiskProvider>()
                  .Setup(c => c.FolderExists(Directory.GetParent(_localContent.Game.Path).FullName))
                  .Returns(false);

            Assert.Throws<RootFolderNotFoundException>(() => Subject.UpgradeContentFile(_contentFile, _localContent));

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
