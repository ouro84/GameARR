using System.Collections.Generic;
using System.IO;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.Download;
using NzbDrone.Core.Download.TrackedDownloads;
using NzbDrone.Core.History;
using NzbDrone.Integration.Test.Fakes;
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

        private const int FileSize = 1024 * 1024;

        private string _torrentFolder;
        private string _watchFolder;
        private GameResource _game;
        private int _platformId;

        private ContentResource Content => Contents.All(ForGame(_game.Id)).Single(c => c.PlatformId == _platformId);

        protected override void InitializeTestTarget()
        {
            base.InitializeTestTarget();

            _torrentFolder = GivenFolder("torrents");
            _watchFolder = GivenFolder("downloads");

            Services.AddIgdbEntries("game-5106.json");
            Services.Releases.Add(new FakeRelease(Title, 2_000_000_000, 1090, 101090));
            Services.Releases.Add(new FakeRelease(OtherGameTitle, 3_000_000_000, 1090, 101090));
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

            _game = AddGame(Games.Lookup("igdb:5106").Single(), "PS2");
            _platformId = _game.Ports.Single(p => p.Title == "PS2").PlatformId;
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var file in Directory.GetFiles(_watchFolder))
            {
                File.Delete(file);
            }

            RefreshDownloads();
        }

        private void RefreshDownloads()
        {
            Commands.PostAndWait(new RefreshMonitoredDownloadsCommand());
            Commands.WaitAll();
        }

        private ReleaseResource FindRelease(string title)
        {
            return Releases.SearchPort(_game.Id, _platformId).Single(r => r.Release.Title == title);
        }

        // The download client is a folder: the test does the download
        private string GivenDownloadedFile()
        {
            var path = Path.Combine(_watchFolder, Title + ".iso");

            File.WriteAllBytes(path, new byte[FileSize]);

            return path;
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
        [Ignore("#88")]
        public void should_import_the_downloaded_file()
        {
            Releases.Grab(FindRelease(Title));

            GivenDownloadedFile();

            // The client waits 30 seconds after the last change to a file
            WaitForCompletion(
                () =>
                {
                    RefreshDownloads();

                    return Content.HasFile;
                },
                60000,
                2000);

            var contentFile = ContentFiles.All(ForGame(_game.Id)).Should().ContainSingle().Subject;

            contentFile.Id.Should().Be(Content.ContentFileId);
            contentFile.PlatformId.Should().Be(_platformId);
            contentFile.Path.Should().StartWith(LibraryFolder + Path.DirectorySeparatorChar);
            Path.GetFileName(contentFile.Path).Should().StartWith("Fatal Frame").And.EndWith(".iso");
            new FileInfo(contentFile.Path).Length.Should().Be(FileSize);

            History.GetByGame(_game.Id).Select(h => (h.ContentId, h.EventType)).Distinct().Should().BeEquivalentTo(new[]
            {
                (Content.Id, ContentHistoryEventType.Grabbed),
                (Content.Id, ContentHistoryEventType.DownloadFolderImported)
            });
        }
    }
}
