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
            _game = new Game()
            {
                Path = @"C:\Test\".AsOsAgnostic()
            };

            _upgrade = new DownloadMessage()
            {
                Game = _game,

                ContentFile = new ContentFile
                {
                    RelativePath = "file1.S01E01E02.mkv"
                },

                OldFiles = new List<DeletedContentFile>
                {
                    new DeletedContentFile(new ContentFile
                    {
                        RelativePath = "file1.S01E01.mkv"
                    },
                        null),
                    new DeletedContentFile(new ContentFile
                    {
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

            Subject.OnRename(_game, new List<RenamedContentFile>());

            Mocker.GetMock<ISynologyIndexerProxy>()
                .Verify(v => v.UpdateFolder(_game.Path), Times.Never());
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

        [Test]
        public void should_update_entire_game_folder_on_rename()
        {
            Subject.OnRename(_game, new List<RenamedContentFile>());

            Mocker.GetMock<ISynologyIndexerProxy>()
                .Verify(v => v.UpdateFolder(@"C:\Test\".AsOsAgnostic()), Times.Once());
        }

        [Test]
        public void should_only_remove_the_elements_of_a_deleted_game()
        {
            var file = new ContentFile { RelativePath = "game.iso" };
            var folder = new ContentFile { RelativePath = "folder", IsFolder = true };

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
            var folder = new ContentFile { RelativePath = "folder", IsFolder = true };

            Subject.OnContentFileDelete(new ContentFileDeleteMessage { Game = _game, ContentFile = folder });
            _upgrade.OldFiles = [new DeletedContentFile(folder, null)];
            Subject.OnDownload(_upgrade);

            Mocker.GetMock<ISynologyIndexerProxy>().Verify(v => v.DeleteFolder(@"C:\Test\folder".AsOsAgnostic()), Times.Exactly(2));
            Mocker.GetMock<ISynologyIndexerProxy>().Verify(v => v.DeleteFile(It.IsAny<string>()), Times.Never());
        }
    }
}
