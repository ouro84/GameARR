using System.Collections.Generic;
using System.IO;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.Download;
using NzbDrone.Core.Download.TrackedDownloads;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.ContentImport;
using NzbDrone.Core.MediaFiles.ContentImport.Manual;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.RootFolders;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.MediaFiles.ContentImport.Manual
{
    [TestFixture]
    public class ManualImportFolderFixture : CoreTest<ManualImportService>
    {
        private string _folder;
        private Game _game;

        [SetUp]
        public void Setup()
        {
            UseRealDisk();

            _folder = Path.Combine(TempFolder, "downloads");
            _game = new Game { Id = 1, Title = "Hades", Path = Path.Combine(TempFolder, "library", "Hades") };

            Directory.CreateDirectory(_folder);
            Directory.CreateDirectory(_game.Path);

            Mocker.GetMock<IGameService>().Setup(s => s.GetGame(1)).Returns(_game);
            Mocker.GetMock<IGameService>().Setup(s => s.GetAllGamePaths()).Returns(new Dictionary<int, string> { { 1, _game.Path } });
            Mocker.GetMock<IGameService>().Setup(s => s.FindAllByTitle(It.IsAny<string>())).Returns([]);
            Mocker.GetMock<IRootFolderService>().Setup(s => s.All()).Returns([new RootFolder { Path = Path.Combine(TempFolder, "library") }]);
            Mocker.GetMock<IParsingService>().Setup(s => s.GetGameMatch(It.IsAny<string>())).Returns(new FindGameResult(null, GameMatchType.Unknown));

            Mocker.GetMock<IMakeImportDecision>()
                  .Setup(s => s.GetImportDecisions(It.IsAny<List<string>>(), It.IsAny<Game>(), It.IsAny<DownloadClientItem>(), It.IsAny<ParsedContentInfo>(), It.IsAny<ParsedContentInfo>(), It.IsAny<bool>()))
                  .Returns<List<string>, Game, DownloadClientItem, ParsedContentInfo, ParsedContentInfo, bool>((paths, game, _, _, _, _) =>
                      paths.Select(path => new ImportDecision(new LocalContent
                      {
                          Path = path,
                          IsFolder = Directory.Exists(path),
                          Game = game,
                          Contents = [],
                          Languages = [Language.Unknown]
                      })).ToList());

            Mocker.GetMock<IMakeImportDecision>()
                  .Setup(s => s.GetImportDecisions(It.IsAny<List<string>>(), _game, null, null, null, false, false))
                  .Returns([]);

            Mocker.SetConstant<IDiskElementService>(Mocker.Resolve<DiskElementService>());
        }

        private string GivenFiles(string folder, params string[] files)
        {
            foreach (var file in files)
            {
                var path = Path.Combine(folder, Path.Combine(file.Split('/')));

                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(path, file);
            }

            return folder;
        }

        [Test]
        public void should_list_each_folder_and_each_file_of_an_unknown_folder_once()
        {
            GivenFiles(_folder, "Hades-TENOKE/hades.exe", "Hades-TENOKE/data/one.bin", "smw.sfc", "readme.nfo");

            var items = Subject.GetMediaFiles(_folder, null, null, false);

            items.Select(i => i.RelativePath).Should().BeEquivalentTo("Hades-TENOKE", "smw.sfc");
            items.Select(i => i.Name).Should().BeEquivalentTo("Hades-TENOKE", "smw");
            items.Single(i => i.Name == "Hades-TENOKE").Size.Should().Be("Hades-TENOKE/hades.exe".Length + "Hades-TENOKE/data/one.bin".Length);
            items.Should().OnlyContain(i => i.Rejections.Single().Reason == ImportRejectionReason.UnknownGame);
        }

        [Test]
        public void should_list_a_download_as_one_game()
        {
            var download = GivenFiles(Path.Combine(_folder, "Hades-TENOKE"), "hades.exe", "data/one.bin", "data/two.iso");
            var item = new DownloadClientItem { DownloadId = "a", Title = "Hades-TENOKE", OutputPath = new OsPath(download) };

            Mocker.GetMock<ITrackedDownloadService>()
                  .Setup(s => s.Find("a"))
                  .Returns(new TrackedDownload { DownloadItem = item, ImportItem = item, RemoteContent = new RemoteContent { Game = _game } });

            Subject.GetMediaFiles(null, "a", null, false).Single().Path.Should().Be(download);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void should_list_the_library_folder_of_a_known_game(bool filterExistingFiles)
        {
            var paths = new List<string> { Path.Combine(_game.Path, "PC", "Hades") };
            var gameFiles = new List<ContentFile> { new() { Id = 1 } };

            Mocker.GetMock<IMediaFileService>().Setup(s => s.GetFilesByGame(1)).Returns(gameFiles);
            Mocker.GetMock<IDiskScanService>()
                  .Setup(s => s.FindUnlinkedElements(_game, It.Is<List<ContentFile>>(l => l.Count == (filterExistingFiles ? 1 : 0))))
                  .Returns(paths.Select(p => new DiskElement(p, true)).ToList());

            Subject.GetMediaFiles(_game.Path, null, 1, filterExistingFiles);

            Mocker.GetMock<IMakeImportDecision>()
                  .Verify(v => v.GetImportDecisions(It.Is<List<string>>(l => l.SequenceEqual(paths)), _game, null, null, null, false, false), Times.Once());
        }
    }
}
