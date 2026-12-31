using System.Collections.Generic;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Notifications;
using NzbDrone.Core.Notifications.Synology;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.NotificationTests
{
    [TestFixture]
    public class SynologyIndexerFixture : CoreTest<SynologyIndexer>
    {
        private Game _game;
        private DownloadMessage _upgrade;

        [SetUp]
        public void SetUp()
        {
            _game = new Game();

            GivenPlatformFolders(@"C:\Test\".AsOsAgnostic());

            _upgrade = new DownloadMessage()
            {
                Game = _game,

                ContentFile = new ContentFile
                {
                    PlatformId = 1,
                    RelativePath = "file1.S01E01E02.mkv"
                },

                OldFiles = new List<DeletedContentFile>
                {
                    new DeletedContentFile(new ContentFile
                    {
                            PlatformId = 1,
                            RelativePath = "file1.S01E01.mkv"
                    },
                        null),
                    new DeletedContentFile(new ContentFile
                    {
                            PlatformId = 1,
                            RelativePath = "file1.S01E02.mkv"
                    },
                        null)
                }
            };

            Subject.Definition = new NotificationDefinition
            {
                Settings = new SynologyIndexerSettings
                {
                   UpdateLibrary = true
                }
            };
        }

        [Test]
        public void should_not_update_library_if_disabled()
        {
            (Subject.Definition.Settings as SynologyIndexerSettings).UpdateLibrary = false;

            Subject.OnRename(_game, [new RenamedContentFile { ContentFile = _upgrade.ContentFile, PreviousPath = @"C:\Test\old.iso".AsOsAgnostic() }]);
            Subject.OnDownload(_upgrade);
            Subject.OnImportComplete(new ImportCompleteMessage { ContentFiles = [_upgrade.ContentFile] });

            Mocker.GetMock<ISynologyIndexerProxy>().VerifyNoOtherCalls();
        }

        [Test]
        public void should_remove_old_contents_on_upgrade()
        {
            Subject.OnDownload(_upgrade);

            Mocker.GetMock<ISynologyIndexerProxy>()
                .Verify(v => v.DeleteFile(@"C:\Test\file1.S01E01.mkv".AsOsAgnostic()), Times.Once());

            Mocker.GetMock<ISynologyIndexerProxy>()
                .Verify(v => v.DeleteFile(@"C:\Test\file1.S01E02.mkv".AsOsAgnostic()), Times.Once());
        }

        [Test]
        public void should_add_new_content_on_upgrade()
        {
            Subject.OnDownload(_upgrade);

            Mocker.GetMock<ISynologyIndexerProxy>()
                .Verify(v => v.AddFile(@"C:\Test\file1.S01E01E02.mkv".AsOsAgnostic()), Times.Once());
        }

        // The folder of the platform holds other games: it is never removed nor read again as a whole
        [Test]
        public void should_only_update_the_elements_of_a_rename()
        {
            Subject.OnRename(_game, [
                new RenamedContentFile { ContentFile = new ContentFile { PlatformId = 1, RelativePath = "new.iso" }, PreviousPath = @"C:\Test\old.iso".AsOsAgnostic() },
                new RenamedContentFile { ContentFile = new ContentFile { PlatformId = 1, RelativePath = "new", IsFolder = true }, PreviousPath = @"C:\Test\old".AsOsAgnostic() }
            ]);

            Mocker.GetMock<ISynologyIndexerProxy>().Verify(v => v.DeleteFile(@"C:\Test\old.iso".AsOsAgnostic()), Times.Once());
            Mocker.GetMock<ISynologyIndexerProxy>().Verify(v => v.AddFile(@"C:\Test\new.iso".AsOsAgnostic()), Times.Once());
            Mocker.GetMock<ISynologyIndexerProxy>().Verify(v => v.DeleteFolder(@"C:\Test\old".AsOsAgnostic()), Times.Once());
            Mocker.GetMock<ISynologyIndexerProxy>().Verify(v => v.AddFolder(@"C:\Test\new".AsOsAgnostic()), Times.Once());
            Mocker.GetMock<ISynologyIndexerProxy>().VerifyNoOtherCalls();
        }

        [Test]
        public void should_only_add_the_imported_elements()
        {
            Subject.OnImportComplete(new ImportCompleteMessage
            {
                Game = _game,
                ContentFiles = [new ContentFile { PlatformId = 1, RelativePath = "game.iso" }, new ContentFile { PlatformId = 1, RelativePath = "folder", IsFolder = true }]
            });

            Mocker.GetMock<ISynologyIndexerProxy>().Verify(v => v.AddFile(@"C:\Test\game.iso".AsOsAgnostic()), Times.Once());
            Mocker.GetMock<ISynologyIndexerProxy>().Verify(v => v.AddFolder(@"C:\Test\folder".AsOsAgnostic()), Times.Once());
            Mocker.GetMock<ISynologyIndexerProxy>().VerifyNoOtherCalls();
        }

        [Test]
        public void should_only_remove_the_elements_of_a_deleted_game()
        {
            var file = new ContentFile { PlatformId = 1, RelativePath = "game.iso" };
            var folder = new ContentFile { PlatformId = 1, RelativePath = "folder", IsFolder = true };

            Subject.OnGameDelete(new GameDeleteMessage(_game, [file, folder], true));

            Mocker.GetMock<ISynologyIndexerProxy>().Verify(v => v.DeleteFile(@"C:\Test\game.iso".AsOsAgnostic()), Times.Once());
            Mocker.GetMock<ISynologyIndexerProxy>().Verify(v => v.DeleteFolder(@"C:\Test\folder".AsOsAgnostic()), Times.Once());
            Mocker.GetMock<ISynologyIndexerProxy>().VerifyNoOtherCalls();
        }

        [Test]
        public void should_remove_nothing_when_the_files_of_a_deleted_game_are_kept()
        {
            Subject.OnGameDelete(new GameDeleteMessage(_game, [], false));

            Mocker.GetMock<ISynologyIndexerProxy>().VerifyNoOtherCalls();
        }

        [Test]
        public void should_remove_a_deleted_folder_as_a_folder()
        {
            var folder = new ContentFile { PlatformId = 1, RelativePath = "folder", IsFolder = true };

            Subject.OnContentFileDelete(new ContentFileDeleteMessage { Game = _game, ContentFile = folder });
            _upgrade.OldFiles = [new DeletedContentFile(folder, null)];
            Subject.OnDownload(_upgrade);

            Mocker.GetMock<ISynologyIndexerProxy>().Verify(v => v.DeleteFolder(@"C:\Test\folder".AsOsAgnostic()), Times.Exactly(2));
            Mocker.GetMock<ISynologyIndexerProxy>().Verify(v => v.DeleteFile(It.IsAny<string>()), Times.Never());
        }
    }
}
