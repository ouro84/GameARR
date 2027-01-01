using System.Collections.Generic;
using System.Collections.Specialized;
using System.IO;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Processes;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.Commands;
using NzbDrone.Core.MediaFiles.ContentImport;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Platforms;
using NzbDrone.Core.Tags;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles
{
    // What an import and a rename do in the folder of a Platform, that two Games and an unknown file share
    [TestFixture]
    public class LibraryImportFixture : LibraryTest<ImportApprovedContents>
    {
        private static readonly string[] OthersFiles = ["ps2/Celeste (2018).iso", "ps2/Tunic (2022).iso", "ps2/Tunic (2022)/notes.txt"];

        [SetUp]
        public void Setup()
        {
            UseRealImport();
            GivenRecycleBin();
            GivenFiles(OthersFiles);
            GivenLinked(Celeste, "ps2/Celeste (2018).iso");
        }

        private string GivenDownload(bool isFolder, string text = "new")
        {
            if (!isFolder)
            {
                return Write(Path.Combine(Downloads, "hades-release.iso"), text);
            }

            var folder = Path.Combine(Downloads, "Hades-RELEASE");

            Write(Path.Combine(folder, "hades.cue"), text);
            Write(Path.Combine(folder, "hades.bin"), text);

            return folder;
        }

        private ImportResult Import(string path, Game game, int platformId)
        {
            var content = GetContent(game, platformId);

            content.Game = game;

            var decision = Mocker.Resolve<IMakeImportDecision>().GetDecision(new LocalContent { Game = game, Contents = [content], Path = path }, null);

            return Subject.Import([decision], true).Single();
        }

        private void VerifyRefused(ImportResult result, string download, string[] files, string reason)
        {
            result.Result.Should().NotBe(ImportResultType.Imported);
            result.Errors.Should().Contain(error => error.Contains(reason));
            LibraryFiles.Should().BeEquivalentTo(files);
            BinFiles.Should().BeEmpty();
            (File.Exists(download) || Directory.Exists(download)).Should().BeTrue();
        }

        private void GivenScript()
        {
            Mocker.GetMock<IConfigService>().SetupGet(s => s.UseScriptImport).Returns(true);
            Mocker.GetMock<ITagRepository>().Setup(s => s.GetTags(It.IsAny<HashSet<int>>())).Returns([]);
        }

        private void VerifyScript(Times times)
        {
            Mocker.GetMock<IProcessProvider>().Verify(v => v.StartAndCapture(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<StringDictionary>()), times);
        }

        [Test]
        public void should_import_next_to_the_other_games([Values] bool isFolder)
        {
            var download = GivenDownload(isFolder);

            Import(download, Hades, Ps2Id).Result.Should().Be(ImportResultType.Imported);

            LibraryFiles.Should().BeEquivalentTo(OthersFiles.Concat(isFolder ? ["ps2/Hades (2020)/hades.cue", "ps2/Hades (2020)/hades.bin"] : ["ps2/Hades (2020).iso"]));
            GetLinkedName(Hades, Ps2Id).Should().Be(isFolder ? "Hades (2020)" : "Hades (2020).iso");
            GetLinkedName(Celeste, Ps2Id).Should().Be("Celeste (2018).iso");
            Files.Single(f => f.GameId == Hades.Id).IsFolder.Should().Be(isFolder);
        }

        [Test]
        public void should_do_the_first_import_of_an_empty_folder()
        {
            GivenPlatformFolder("snes");

            var snesId = Mocker.Resolve<IPlatformService>().FindByKey("snes").Id;
            var game = GivenGame("Zelda", 1991, snesId);

            Import(Write(Path.Combine(Downloads, "zelda.sfc")), game, snesId).Result.Should().Be(ImportResultType.Imported);

            GetLinkedName(game, snesId).Should().Be("Zelda (1991).sfc");
        }

        // The rows of both games would have the same name for a moment
        [Test]
        public void should_replace_a_game_under_the_same_name([Values] bool hasBin)
        {
            GivenRecycleBin(hasBin);
            Write(GetPath("ps2/Hades (2020).iso"), "old");

            var previousFile = GivenLinked(Hades, "ps2/Hades (2020).iso");

            Import(GivenDownload(false), Hades, Ps2Id).Result.Should().Be(ImportResultType.Imported);

            File.ReadAllText(GetPath("ps2/Hades (2020).iso")).Should().Be("new");
            LibraryFiles.Should().BeEquivalentTo(OthersFiles.Append("ps2/Hades (2020).iso"));
            BinFiles.Should().BeEquivalentTo(hasBin ? ["Hades (2020).iso"] : []);
            Files.Should().HaveCount(2);
            Files.Should().NotContain(f => f.Id == previousFile.Id);
            GetLinkedName(Hades, Ps2Id).Should().Be("Hades (2020).iso");
        }

        [Test]
        public void should_replace_a_file_by_a_folder()
        {
            GivenFiles("ps2/Hades (2020).iso");
            GivenLinked(Hades, "ps2/Hades (2020).iso");

            Import(GivenDownload(true), Hades, Ps2Id).Result.Should().Be(ImportResultType.Imported);

            LibraryFiles.Should().BeEquivalentTo(OthersFiles.Concat(["ps2/Hades (2020)/hades.cue", "ps2/Hades (2020)/hades.bin"]));
            BinFiles.Should().Equal("Hades (2020).iso");
        }

        // An emulator writes its saves under the name of the game
        [Test]
        public void should_replace_a_game_and_keep_the_save_next_to_it(
            [Values("Hades (2020).srm", "Hades (2020).SAV", "Hades (2020).state", "Hades (2020).state1", "Hades (2020).txt", "Hades (2020).png")] string save,
            [Values] bool isFolder)
        {
            GivenFiles("ps2/Hades (2020).iso", "ps2/" + save);
            GivenLinked(Hades, "ps2/Hades (2020).iso");

            var saveText = File.ReadAllText(GetPath("ps2/" + save));

            Import(GivenDownload(isFolder), Hades, Ps2Id).Result.Should().Be(ImportResultType.Imported);

            File.ReadAllText(GetPath("ps2/" + save)).Should().Be(saveText);
            BinFiles.Should().Equal("Hades (2020).iso");
        }

        // The other file is linked, then unknown
        [Test]
        public void should_refuse_a_name_that_is_taken(
            [Values("Hades (2020).iso", "Hades (2020).chd", "Hades (2020)/game.iso", "HADES (2020).ISO", "hades (2020)/game.iso")] string otherElement,
            [Values] bool isLinked,
            [Values] bool isFolder,
            [Values] bool hasScript)
        {
            GivenFiles("ps2/" + otherElement);

            if (isLinked)
            {
                GivenLinked(GivenGame("Hades", 2020, Ps2Id), "ps2/" + otherElement.Split('/')[0], otherElement.Contains('/'));
            }

            if (hasScript)
            {
                GivenScript();
            }

            var files = LibraryFiles;
            var download = GivenDownload(isFolder);

            VerifyRefused(Import(download, Hades, Ps2Id), download, files, isLinked ? "which is linked to Hades" : "which is not linked to any game");
            GetLinkedName(Hades, Ps2Id).Should().BeNull();
            VerifyScript(Times.Never());
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_refuse_the_name_of_an_empty_folder()
        {
            Directory.CreateDirectory(GetPath("ps2/Hades (2020)"));

            var download = GivenDownload(true);

            VerifyRefused(Import(download, Hades, Ps2Id), download, OthersFiles, "which is not linked to any game");
            VerifyFolderExists("ps2/Hades (2020)");
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_keep_the_previous_game_when_the_name_is_taken()
        {
            GivenFiles("ps2/hades-old.iso", "ps2/Hades (2020).chd");
            GivenLinked(Hades, "ps2/hades-old.iso");

            var files = LibraryFiles;
            var download = GivenDownload(false);

            VerifyRefused(Import(download, Hades, Ps2Id), download, files, "Hades (2020).chd");
            GetLinkedName(Hades, Ps2Id).Should().Be("hades-old.iso");
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_refuse_when_the_disk_is_not_plugged_in([Values] bool isMissing, [Values] bool hasPreviousGame)
        {
            if (hasPreviousGame)
            {
                GivenLinked(Hades, "ps2/Hades (2020).iso");
            }

            Directory.Delete(GetPath("ps2"), true);

            if (!isMissing)
            {
                Directory.CreateDirectory(GetPath("ps2"));
            }

            var download = GivenDownload(false);
            var fileCount = Files.Count;

            VerifyRefused(Import(download, Hades, Ps2Id), download, [], isMissing ? "does not exist" : "may not be plugged in");
            Directory.Exists(GetPath("ps2")).Should().Be(!isMissing);
            Files.Should().HaveCount(fileCount);
        }

        // The disk leaves between the decision and the import
        [Test]
        public void should_refuse_when_the_disk_is_unplugged_after_the_decision([Values] bool isMissing)
        {
            GivenFiles("ps2/Hades (2020).iso");
            GivenLinked(Hades, "ps2/Hades (2020).iso");

            var download = GivenDownload(false);
            var decision = Mocker.Resolve<IMakeImportDecision>().GetDecision(new LocalContent { Game = Hades, Contents = [GetContent(Hades, Ps2Id)], Path = download }, null);

            Directory.Delete(GetPath("ps2"), true);

            if (!isMissing)
            {
                Directory.CreateDirectory(GetPath("ps2"));
            }

            VerifyRefused(Subject.Import([decision], true).Single(), download, [], "ps2");
            Directory.Exists(GetPath("ps2")).Should().Be(!isMissing);
            GetLinkedName(Hades, Ps2Id).Should().Be("Hades (2020).iso");
            ExceptionVerification.ExpectedWarns(1);
        }

        // The queue shows it before anything is tried
        [Test]
        public void should_give_the_reason_in_the_decision()
        {
            Directory.Delete(GetPath("ps2"), true);

            var decision = Mocker.Resolve<IMakeImportDecision>().GetDecision(new LocalContent { Game = Hades, Contents = [GetContent(Hades, Ps2Id)], Path = GivenDownload(false) }, null);

            decision.Rejections.Select(r => r.Reason).Should().Equal(ImportRejectionReason.PlatformFolderUnusable);
        }

        [Test]
        public void should_refuse_when_the_platform_has_no_folder()
        {
            GivenNoPlatformFolder(PcId);

            var download = GivenDownload(true);

            VerifyRefused(Import(download, Hades, PcId), download, OthersFiles, "No folder is set for");
        }

        [Test]
        public void should_never_import_an_element_of_the_library_as_a_download()
        {
            var files = LibraryFiles;
            var decision = new ImportDecision(new LocalContent { Game = Hades, Contents = [GetContent(Hades, Ps2Id)], Path = GetPath("ps2/Tunic (2022).iso") });

            Subject.Import([decision], true).Single().Result.Should().NotBe(ImportResultType.Imported);

            LibraryFiles.Should().BeEquivalentTo(files);
            GetLinkedName(Hades, Ps2Id).Should().BeNull();
            ExceptionVerification.ExpectedWarns(1);
        }

        [TestCase("Celeste (2018).iso", "It is already linked to Celeste")]
        [TestCase("Tunic (2022)/notes.txt", "It is not directly in the folder of")]
        public void should_refuse_to_link(string element, string reason)
        {
            var files = LibraryFiles;
            var decision = new ImportDecision(new LocalContent { Game = Hades, Contents = [GetContent(Hades, Ps2Id)], Path = GetPath("ps2/" + element) });

            Subject.Import([decision], false).Single().Errors.Should().Contain(error => error.Contains(reason));

            LibraryFiles.Should().BeEquivalentTo(files);
            GetLinkedName(Hades, Ps2Id).Should().BeNull();
            GetLinkedName(Celeste, Ps2Id).Should().Be("Celeste (2018).iso");
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_refuse_to_link_the_element_of_another_platform()
        {
            var decision = new ImportDecision(new LocalContent { Game = Hades, Contents = [GetContent(Hades, PcId)], Path = GetPath("ps2/Tunic (2022).iso") });

            Subject.Import([decision], false).Single().Errors.Should().Contain(error => error.Contains("another platform"));

            GetLinkedName(Hades, PcId).Should().BeNull();
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_link_an_unknown_element_where_it_is()
        {
            var files = LibraryFiles;
            var decision = new ImportDecision(new LocalContent { Game = Hades, Contents = [GetContent(Hades, Ps2Id)], Path = GetPath("ps2/Tunic (2022).iso") });

            Subject.Import([decision], false).Single().Result.Should().Be(ImportResultType.Imported);

            LibraryFiles.Should().BeEquivalentTo(files);
            GetLinkedName(Hades, Ps2Id).Should().Be("Tunic (2022).iso");
        }

        [Test]
        public void should_only_replace_on_its_own_platform_a_name_that_two_platforms_have()
        {
            Write(GetPath("pc/Hades (2020).iso"), "pc");
            Write(GetPath("ps2/Hades (2020).iso"), "old");
            GivenLinked(Hades, "pc/Hades (2020).iso");
            GivenLinked(Hades, "ps2/Hades (2020).iso");

            Import(GivenDownload(false), Hades, Ps2Id).Result.Should().Be(ImportResultType.Imported);

            File.ReadAllText(GetPath("pc/Hades (2020).iso")).Should().Be("pc");
            File.ReadAllText(GetPath("ps2/Hades (2020).iso")).Should().Be("new");
            GetLinkedName(Hades, PcId).Should().Be("Hades (2020).iso");
        }

        // The game itself is where the script put it, or the script asks for the usual move
        [Test]
        public void should_run_the_script_when_the_name_is_free([Values] bool isMovedByScript)
        {
            GivenScript();
            Mocker.GetMock<IProcessProvider>()
                  .Setup(s => s.StartAndCapture(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<StringDictionary>()))
                  .Returns<string, string, StringDictionary>((_, _, variables) =>
                  {
                      if (!isMovedByScript)
                      {
                          return new ProcessOutput { Lines = [new ProcessOutputLine(ProcessOutputLevel.Standard, "[MoveStatus] DeferMove")] };
                      }

                      File.Move(variables["GameARR_SourcePath"], variables["GameARR_DestinationPath"]);

                      return new ProcessOutput();
                  });

            Import(GivenDownload(false), Hades, Ps2Id).Result.Should().Be(ImportResultType.Imported);

            VerifyScript(Times.Once());
            LibraryFiles.Should().BeEquivalentTo(OthersFiles.Append("ps2/Hades (2020).iso"));
            GetLinkedName(Hades, Ps2Id).Should().Be("Hades (2020).iso");
        }

        [Test]
        public void should_not_link_what_the_script_did_not_write([Values("Celeste (2018).iso", "Tunic (2022).iso")] string name)
        {
            GivenScript();
            Mocker.GetMock<IProcessProvider>()
                  .Setup(s => s.StartAndCapture(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<StringDictionary>()))
                  .Returns(new ProcessOutput
                  {
                      Lines =
                      [
                          new ProcessOutputLine(ProcessOutputLevel.Standard, $"[MediaFile] {GetPath("ps2/" + name)}"),
                          new ProcessOutputLine(ProcessOutputLevel.Standard, "[MoveStatus] MoveComplete")
                      ]
                  });

            var result = Import(GivenDownload(false), Hades, Ps2Id);

            result.Result.Should().NotBe(ImportResultType.Imported);
            result.Errors.Should().Contain(error => error.Contains("already in the library"));
            LibraryFiles.Should().BeEquivalentTo(OthersFiles);
            GetLinkedName(Hades, Ps2Id).Should().BeNull();
            GetLinkedName(Celeste, Ps2Id).Should().Be("Celeste (2018).iso");
            ExceptionVerification.ExpectedWarns(1);
        }

        // The script says that it moved the game, and did nothing
        [Test]
        public void should_keep_the_previous_game_when_the_script_wrote_nothing()
        {
            GivenFiles("ps2/hades-old.iso");
            GivenLinked(Hades, "ps2/hades-old.iso");
            GivenScript();
            Mocker.GetMock<IProcessProvider>()
                  .Setup(s => s.StartAndCapture(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<StringDictionary>()))
                  .Returns(new ProcessOutput());

            var files = LibraryFiles;
            var download = GivenDownload(false);

            VerifyRefused(Import(download, Hades, Ps2Id), download, files, "did not import the game");
            GetLinkedName(Hades, Ps2Id).Should().Be("hades-old.iso");
            ExceptionVerification.IgnoreWarns();
        }

        private void Rename(ContentFile file)
        {
            Mocker.Resolve<RenameContentFileService>().Execute(new RenameFilesCommand(file.GameId, [file.Id]));
        }

        [Test]
        public void should_rename_a_game_and_leave_the_others()
        {
            GivenFiles("ps2/hades.iso");
            Directory.CreateDirectory(GetPath("ps2/empty/empty"));
            Rename(GivenLinked(Hades, "ps2/hades.iso"));

            LibraryFiles.Should().BeEquivalentTo(OthersFiles.Append("ps2/Hades (2020).iso"));
            GetLinkedName(Hades, Ps2Id).Should().Be("Hades (2020).iso");
            VerifyFolderExists("ps2/empty/empty");
        }

        [TestCase("Hades (2020).iso", true)]
        [TestCase("Hades (2020).iso", false)]
        [TestCase("HADES (2020).chd", true)]
        [TestCase("Hades (2020)/game.iso", false)]
        public void should_not_rename_to_a_name_that_is_taken(string otherElement, bool isLinked)
        {
            GivenFiles("ps2/hades-release.iso", "ps2/" + otherElement);

            var file = GivenLinked(Hades, "ps2/hades-release.iso");

            if (isLinked)
            {
                GivenLinked(GivenGame("Hades", 2020, Ps2Id), "ps2/" + otherElement);
            }

            var files = LibraryFiles;

            Rename(file);

            LibraryFiles.Should().BeEquivalentTo(files);
            GetLinkedName(Hades, Ps2Id).Should().Be("hades-release.iso");
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_only_change_the_case_of_a_name()
        {
            GivenFiles("ps2/hades (2020).iso");
            Rename(GivenLinked(Hades, "ps2/hades (2020).iso"));

            LibraryFiles.Should().BeEquivalentTo(OthersFiles.Append("ps2/Hades (2020).iso"));
            GetLinkedName(Hades, Ps2Id).Should().Be("Hades (2020).iso");
        }
    }
}
