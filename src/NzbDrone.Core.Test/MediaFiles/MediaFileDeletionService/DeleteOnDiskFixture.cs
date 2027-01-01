using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.Exceptions;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.Commands;
using NzbDrone.Core.Platforms;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.MediaFileDeletionService
{
    // What remains on disk after a deletion, in folders that two Games share
    [TestFixture]
    public class DeleteOnDiskFixture : LibraryTest<Core.MediaFiles.MediaFileDeletionService>
    {
        private static readonly string[] OthersFiles = ["pc/Celeste (2018)/celeste.exe", "pc/Tunic (2022)/tunic.exe", "ps2/Celeste (2018).iso", "ps2/Tunic (2022).iso"];

        private ContentFile _folderFile;
        private ContentFile _file;

        [SetUp]
        public void Setup()
        {
            GivenFiles("pc/Hades (2020)/hades.exe", "pc/Hades (2020)/data/level.bin", "ps2/Hades (2020).iso");
            GivenFiles(OthersFiles);

            _folderFile = GivenLinked(Hades, "pc/Hades (2020)", true);
            _file = GivenLinked(Hades, "ps2/Hades (2020).iso");
            GivenLinked(Celeste, "pc/Celeste (2018)", true);
            GivenLinked(Celeste, "ps2/Celeste (2018).iso");
        }

        private void VerifyIsInDatabase(ContentFile contentFile, bool isExpected)
        {
            Files.Any(f => f.Id == contentFile.Id).Should().Be(isExpected);
        }

        private void VerifyRefused(ContentFile contentFile)
        {
            var files = LibraryFiles;

            Assert.Throws<NzbDroneClientException>(() => Subject.DeleteContentFile(contentFile)).StatusCode.Should().Be(HttpStatusCode.Conflict);

            LibraryFiles.Should().BeEquivalentTo(files);
            VerifyIsInDatabase(contentFile, true);
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_delete_the_whole_folder_of_a_game_and_nothing_else([Values] bool hasBin)
        {
            GivenRecycleBin(hasBin);

            Subject.DeleteContentFile(_folderFile);

            LibraryFiles.Should().BeEquivalentTo(OthersFiles.Append("ps2/Hades (2020).iso"));
            BinFiles.Should().BeEquivalentTo(hasBin ? ["Hades (2020)/hades.exe", "Hades (2020)/data/level.bin"] : []);
            VerifyIsInDatabase(_folderFile, false);
            Files.Should().HaveCount(3);
        }

        // An import by hard link shares its files with the torrent
        [Test]
        public void should_leave_a_seeding_torrent_as_it_is([Values] bool hasBin)
        {
            GivenRecycleBin(hasBin);

            var date = new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc);
            var links = new Dictionary<string, string>
            {
                { Path.Combine(Downloads, "Hades", "hades.exe"), GetPath("pc/Hades (2020)/hades.exe") },
                { Path.Combine(Downloads, "Hades", "data", "level.bin"), GetPath("pc/Hades (2020)/data/level.bin") },
                { Path.Combine(Downloads, "Hades.iso"), GetPath("ps2/Hades (2020).iso") }
            };

            foreach (var (source, link) in links)
            {
                Write(source);
                File.SetLastWriteTimeUtc(source, date);
                File.Delete(link);
                Mocker.Resolve<IDiskProvider>().TryCreateHardLink(source, link).Should().BeTrue();
            }

            Subject.DeleteContentFile(_folderFile);
            Subject.DeleteContentFile(_file);

            LibraryFiles.Should().BeEquivalentTo(OthersFiles);
            links.Keys.Should().OnlyContain(path => File.ReadAllText(path) == Path.GetFileName(path));
            links.Keys.Select(File.GetLastWriteTimeUtc).Should().OnlyContain(d => d == date);
        }

        [Test]
        public void should_delete_every_file_of_a_game_with_the_command()
        {
            GivenRecycleBin();

            Subject.Execute(new DeleteGameFilesCommand { GameIds = [Hades.Id] });

            LibraryFiles.Should().BeEquivalentTo(OthersFiles);
            BinFiles.Should().BeEquivalentTo("Hades (2020)/hades.exe", "Hades (2020)/data/level.bin", "Hades (2020).iso");
            Files.Should().OnlyContain(f => f.GameId == Celeste.Id);
        }

        [Test]
        public void should_keep_the_folder_of_the_platform_when_its_only_game_is_deleted([Values] bool hasBin)
        {
            GivenRecycleBin(hasBin);
            OthersFiles.ToList().ForEach(path => File.Delete(GetPath(path)));
            Mocker.Resolve<IMediaFileRepository>().DeleteForGames([Celeste.Id]);

            Subject.DeleteContentFile(_file);

            VerifyFolderExists("ps2");
            Directory.GetFileSystemEntries(GetPath("ps2")).Should().BeEmpty();
        }

        // An empty name or a dot is the folder of the Platform. The others are not directly in it.
        [TestCase("")]
        [TestCase(".")]
        [TestCase("..")]
        [TestCase("...")]
        [TestCase("../ps2")]
        [TestCase("Hades (2020)/../..")]
        [TestCase("Hades (2020)/data")]
        [TestCase("Hades (2020)/")]
        public void should_refuse_what_is_not_directly_in_the_folder_of_the_platform(string relativePath)
        {
            _folderFile.RelativePath = relativePath;

            VerifyRefused(_folderFile);
        }

        [Test]
        public void should_refuse_an_absolute_path()
        {
            _folderFile.RelativePath = GetPath("pc/Celeste (2018)");

            VerifyRefused(_folderFile);
        }

        [Test]
        public void should_refuse_a_file_that_another_game_is_linked_to()
        {
            _file.RelativePath = "Celeste (2018).iso";

            VerifyRefused(_file);
        }

        [Test]
        public void should_refuse_everything_when_the_disk_is_not_plugged_in([Values] bool isMissing)
        {
            Directory.Delete(GetPath("ps2"), true);

            if (!isMissing)
            {
                Directory.CreateDirectory(GetPath("ps2"));
            }

            VerifyRefused(_file);
            Directory.Exists(GetPath("ps2")).Should().Be(!isMissing);

            Subject.Execute(new DeleteGameFilesCommand { GameIds = [Hades.Id] });

            VerifyIsInDatabase(_file, true);
            VerifyIsInDatabase(_folderFile, false);
            ExceptionVerification.ExpectedErrors(1);
        }

        [Test]
        public void should_refuse_a_file_whose_platform_has_no_folder()
        {
            GivenNoPlatformFolder(Ps2Id);

            VerifyRefused(_file);
        }

        [Test]
        public void should_delete_nothing_on_disk_when_the_element_is_no_longer_there()
        {
            File.Delete(GetPath("ps2/Hades (2020).iso"));

            Subject.DeleteContentFile(_file);

            LibraryFiles.Should().BeEquivalentTo(OthersFiles.Concat(["pc/Hades (2020)/hades.exe", "pc/Hades (2020)/data/level.bin"]));
            VerifyIsInDatabase(_file, false);
        }

        [Test]
        public void should_not_delete_a_folder_that_took_the_place_of_a_linked_file()
        {
            var files = LibraryFiles;

            _folderFile.IsFolder = false;
            Subject.DeleteContentFile(_folderFile);

            LibraryFiles.Should().BeEquivalentTo(files);
            VerifyIsInDatabase(_folderFile, false);
        }

        [Test]
        public void should_keep_the_record_of_a_game_that_is_running()
        {
            WindowsOnly();

            var files = LibraryFiles;

            using (File.Open(GetPath("pc/Hades (2020)/data/level.bin"), FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                Assert.Throws<NzbDroneClientException>(() => Subject.DeleteContentFile(_folderFile));
            }

            LibraryFiles.Should().BeEquivalentTo(files);
            VerifyIsInDatabase(_folderFile, true);
            ExceptionVerification.ExpectedErrors(1);
        }

        [Test]
        public void should_leave_the_empty_folders_around_a_deleted_file()
        {
            Directory.CreateDirectory(GetPath("ps2/empty"));

            Subject.DeleteContentFile(_file);

            VerifyFolderExists("ps2/empty");
        }

        [Test]
        public void should_only_delete_the_element_when_the_folder_of_the_platform_holds_another_one()
        {
            var folder = Mocker.Resolve<IPlatformService>().GetById(Ps2Id);

            folder.Path = Library;
            Mocker.Resolve<IPlatformService>().Update(folder);
            GivenFiles("Hades (2020).iso", "unknown.iso");

            Subject.DeleteContentFile(_file);

            File.Exists(GetPath("Hades (2020).iso")).Should().BeFalse();
            LibraryFiles.Should().Contain(["unknown.iso", "ps2/Hades (2020).iso", "pc/Hades (2020)/hades.exe"]);
        }
    }
}
