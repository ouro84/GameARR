using System.Collections.Generic;
using System.IO;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.Download;
using NzbDrone.Core.Download.TrackedDownloads;
using NzbDrone.Core.History;
using NzbDrone.Core.MediaFiles.Commands;
using NzbDrone.Integration.Test.Fakes;
using Sonarr.Api.V5.ContentFiles;
using Sonarr.Api.V5.Contents;
using Sonarr.Api.V5.Games;
using Sonarr.Api.V5.Release;

namespace NzbDrone.Integration.Test
{
    [TestFixture]
    public class DownloadFixture : GameIntegrationTest
    {
        // The European title of Fatal Frame
        private const string Title = "[PS2] Project Zero [EU - MULTI] ISO";
        private const string OtherGameTitle = "[PS2] Project Zero II - Crimson Butterfly [EU - MULTI] ISO";

        // No recorded title for these: same form as the others
        private const string CartridgeTitle = "[SNES] Chrono Trigger [US] SFC";
        private const string FolderTitle = "[PS1] Chrono Trigger [US]";

        private const int FileSize = 1024 * 1024;

        private string _torrentFolder;
        private string _watchFolder;
        private GameResource _game;
        private GameResource _otherGame;
        private int _platformId;
        private string _unknownFile;

        private ContentResource Content => GetContent(_game, _platformId);

        protected override void InitializeTestTarget()
        {
            base.InitializeTestTarget();

            _torrentFolder = GivenFolder("torrents");
            _watchFolder = GivenFolder("downloads");

            Services.AddIgdbEntries("game-5106.json", "game-1802.json", "descendants-1802.json");
            Services.Releases.Add(new FakeRelease(Title, 2_000_000_000, 1090, 101090));
            Services.Releases.Add(new FakeRelease(OtherGameTitle, 3_000_000_000, 1090, 101090));
            Services.Releases.Add(new FakeRelease(CartridgeTitle, 4_000_000, 1090));
            Services.Releases.Add(new FakeRelease(FolderTitle, 700_000_000, 1090));
            Services.Releases.Add(new FakeRelease("[PS2] Rule Of Rose [EU-MULTI] ISO", 4_000_000_000, 1180, 101080));

            var indexer = Indexers.GetTemplate("Torznab", new Dictionary<string, object> { { "baseUrl", Services.Url } });

            indexer.EnableInteractiveSearch = true;
            Indexers.Post(indexer);

            var downloadClient = DownloadClients.GetTemplate("TorrentBlackhole", new Dictionary<string, object>
            {
                { "torrentFolder", _torrentFolder },
                { "watchFolder", _watchFolder }
            });

            downloadClient.Enable = true;
            DownloadClients.Post(downloadClient);

            GivenIgdbKeys();
            GivenPlatformFolder("ps2");
            GivenPlatformFolder("snes");
            GivenPlatformFolder("ps1");

            _game = AddGame(Games.Lookup("igdb:5106").Single(), "PS2");
            _platformId = GetPlatformId(_game, "PS2");

            // A game that the user put in the same folder
            _unknownFile = Path.Combine(Platforms.Get(_platformId).Path, "Unknown Game.iso");
            File.WriteAllText(_unknownFile, "unknown");

            _otherGame = AddGame(Games.Lookup("igdb:1802").Single(), "SNES", "PS1");
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var file in Directory.GetFiles(_watchFolder).Concat(Directory.GetFiles(_torrentFolder)))
            {
                File.Delete(file);
            }

            foreach (var folder in Directory.GetDirectories(_watchFolder))
            {
                Directory.Delete(folder, true);
            }

            RefreshDownloads();
        }

        private static int GetPlatformId(GameResource game, string platform)
        {
            return game.Ports.Single(p => p.Title == platform).PlatformId;
        }

        private ContentResource GetContent(GameResource game, int platformId)
        {
            return Contents.All(ForGame(game.Id)).Single(c => c.PlatformId == platformId);
        }

        private void RefreshDownloads()
        {
            Commands.PostAndWait(new RefreshMonitoredDownloadsCommand());
            Commands.WaitAll();
        }

        private ReleaseResource FindRelease(string title)
        {
            return FindRelease(_game, _platformId, title);
        }

        private ReleaseResource FindRelease(GameResource game, int platformId, string title)
        {
            return Releases.SearchPort(game.Id, platformId).Single(r => r.Release.Title == title);
        }

        // The download client is a folder: the test does the download
        private string GivenDownloadedFile()
        {
            return GivenDownloadedFile(Title + ".iso");
        }

        private string GivenDownloadedFile(params string[] names)
        {
            var path = Path.Combine([_watchFolder, .. names]);

            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, new byte[FileSize]);

            return path;
        }

        private ContentFileResource WaitForImport(GameResource game, int platformId)
        {
            // The client waits 30 seconds after the last change to a file
            WaitForCompletion(
                () =>
                {
                    RefreshDownloads();

                    return GetContent(game, platformId).HasFile;
                },
                60000,
                2000);

            var contentFile = ContentFiles.All(ForGame(game.Id)).Should().ContainSingle(f => f.PlatformId == platformId).Subject;

            contentFile.Id.Should().Be(GetContent(game, platformId).ContentFileId);
            Path.GetDirectoryName(contentFile.Path).Should().Be(Platforms.Get(platformId).Path);
            File.ReadAllText(_unknownFile).Should().Be("unknown");

            return contentFile;
        }

        [Test]
        public void should_find_the_releases_of_a_game()
        {
            var releases = Releases.SearchPort(_game.Id, _platformId);

            releases.Select(r => r.Release.Title).Should().BeEquivalentTo(Title, OtherGameTitle);

            var release = releases.Single(r => r.Release.Title == Title);

            release.MappedGameId.Should().Be(_game.Id);
            release.MappedPlatformId.Should().Be(_platformId);
            release.MappedContentInfo.Select(c => c.Id).Should().Equal(Content.Id);
            release.DownloadAllowed.Should().BeTrue();

            var otherGame = releases.Single(r => r.Release.Title == OtherGameTitle);

            otherGame.MappedGameId.Should().BeNull();
            otherGame.DownloadAllowed.Should().BeFalse();
            otherGame.Decision.Rejections.Select(r => r.Reason).Should().Equal(DownloadRejectionReason.UnknownGame);
            otherGame.Decision.Rejections.Should().OnlyContain(r => r.Message.Length > 0);
        }

        [Test]
        public void should_find_the_releases_of_a_content()
        {
            Releases.SearchContent(Content.Id).Where(r => r.MappedGameId == _game.Id).Select(r => r.Release.Title).Should().Equal(Title);
        }

        [Test]
        public void should_send_the_chosen_release_to_the_download_client()
        {
            Releases.Grab(FindRelease(Title));

            Directory.GetFiles(_torrentFolder).Select(Path.GetFileName).Should().Equal(Title + ".torrent");

            var file = GivenDownloadedFile();

            RefreshDownloads();

            var item = Queue.GetPaged(1, 10, "title", "asc").Records.Should().ContainSingle().Subject;

            item.GameId.Should().Be(_game.Id);
            item.ContentIds.Should().Equal(Content.Id);
            item.Ports.Select(p => p.PlatformId).Should().Equal(_platformId);
            item.OutputPath.Should().Be(file);
            item.TrackedDownloadState.Should().Be(TrackedDownloadState.Downloading);
        }

        [Test]
        public void should_import_the_downloaded_file()
        {
            Releases.Grab(FindRelease(Title));

            GivenDownloadedFile();

            var contentFile = WaitForImport(_game, _platformId);

            Path.GetFileName(contentFile.Path).Should().StartWith("Fatal Frame").And.EndWith(".iso");
            new FileInfo(contentFile.Path).Length.Should().Be(FileSize);

            History.GetByGame(_game.Id).Select(h => (h.ContentId, h.EventType)).Distinct().Should().BeEquivalentTo(new[]
            {
                (Content.Id, ContentHistoryEventType.Grabbed),
                (Content.Id, ContentHistoryEventType.DownloadFolderImported)
            });
        }

        [Test]
        public void should_import_the_cartridge_of_a_downloaded_folder()
        {
            var platformId = GetPlatformId(_otherGame, "SNES");

            Releases.Grab(FindRelease(_otherGame, platformId, CartridgeTitle));

            GivenDownloadedFile(CartridgeTitle, "Chrono Trigger (USA).sfc");
            GivenDownloadedFile(CartridgeTitle, "readme.nfo");

            var contentFile = WaitForImport(_otherGame, platformId);

            Path.GetFileName(contentFile.Path).Should().StartWith("Chrono Trigger").And.EndWith(".sfc");
            new FileInfo(contentFile.Path).Length.Should().Be(FileSize);
            contentFile.Size.Should().Be(FileSize);
        }

        [Test]
        public void should_import_a_downloaded_folder_as_one_game()
        {
            var platformId = GetPlatformId(_otherGame, "PS1");

            Releases.Grab(FindRelease(_otherGame, platformId, FolderTitle));

            GivenDownloadedFile(FolderTitle, "Chrono Trigger.cue");
            GivenDownloadedFile(FolderTitle, "Chrono Trigger.bin");

            var contentFile = WaitForImport(_otherGame, platformId);

            Directory.GetFiles(contentFile.Path).Select(Path.GetFileName).Should().BeEquivalentTo("Chrono Trigger.cue", "Chrono Trigger.bin");
            contentFile.Size.Should().Be(2 * FileSize);

            // A scan keeps the folder as the only file of the port
            Commands.PostAndWait(new RescanGameCommand(_otherGame.Id));
            Commands.WaitAll();

            var scannedFile = ContentFiles.All(ForGame(_otherGame.Id)).Should().ContainSingle(f => f.PlatformId == platformId).Subject;

            scannedFile.Id.Should().Be(contentFile.Id);
            scannedFile.Path.Should().Be(contentFile.Path);
        }
    }
}
