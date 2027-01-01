using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.IO;
using System.Linq;
using System.Text;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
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
    // The folders that ES-DE shows as one game: X.m3u that holds X.m3u, and X.ps3. On real files.
    [TestFixture]
    public class FolderLayoutFixture : LibraryTest<ImportApprovedContents>
    {
        public enum Import
        {
            Move,
            Copy,
            HardLink
        }

        private const string Name = "Final Fantasy VII (1997)";
        private const string UnknownPlaylist = "Tunic (2022).m3u/Tunic.m3u";

        private static readonly string[] ChangingCalls = ["CreateFolder", "MoveFile", "MoveFolder", "CopyFile", "DeleteFile", "DeleteFolder", "WriteAllText"];
        private static readonly string[] TwoDiscs = ["ff7 (Disc 1).cue", "ff7 (Disc 1).bin", "ff7 (Disc 2).cue", "ff7 (Disc 2).bin"];
        private static readonly byte[] TwoDiscsPlaylist = Encoding.UTF8.GetBytes("ff7 (Disc 1).cue\nff7 (Disc 2).cue\n");

        // Neither the order, the comments, the line ends nor the byte order mark that GameARR would write
        private static readonly byte[] ReleasePlaylist = [0xEF, 0xBB, 0xBF, .. Encoding.UTF8.GetBytes("#EXTM3U\r\nff7 (Disc 2).cue\r\n\r\n./ff7 (Disc 1).cue")];

        private string _download;
        private int _changes;
        private int _failingChange;
        private bool _isCut;
        private string _unreadableExtension;

        [SetUp]
        public void Setup()
        {
            _download = Path.Combine(Downloads, "FF7-RELEASE");
            _changes = 0;
            _failingChange = 0;
            _isCut = false;
            _unreadableExtension = null;

            var disk = DiskProbe<IDiskProvider>.Create(Mocker.Resolve<IDiskProvider>(), CallDisk);
            var transfer = new DiskElementTransferService(disk, new DiskTransferService(disk, TestLogger), TestLogger);

            Mocker.SetConstant(disk);
            Mocker.SetConstant<IDiskElementTransferService>(transfer);
            Mocker.SetConstant<IRecycleBinProvider>(new RecycleBinProvider(transfer, disk, Mocker.Resolve<IConfigService>(), Mocker.Resolve<IPlatformFolderService>(), Mocker.Resolve<IPlatformPathService>(), TestLogger));
            Mocker.SetConstant<IElementLayoutService>(new ElementLayoutService(disk, Mocker.Resolve<IDiskElementService>(), Mocker.Resolve<IPlatformService>(), TestLogger));

            UseRealImport();
            GivenRecycleBin();
        }

        // A write fails as on a full disk: a part of the file is there. Nothing changes any more after a cut.
        private object CallDisk(string method, object[] arguments, Func<object> call)
        {
            if (method == "ReadAllText" && _unreadableExtension != null && ((string)arguments[0]).EndsWith(_unreadableExtension))
            {
                throw new IOException("Unreadable");
            }

            if (ChangingCalls.Contains(method) && (++_changes == _failingChange || (_isCut && _changes > _failingChange)))
            {
                if (method == "WriteAllText" && _changes == _failingChange)
                {
                    File.WriteAllText((string)arguments[0], "ff");
                }

                throw new IOException("Failure of " + method);
            }

            return call();
        }

        private Game GivenGameOn(string platformKey, out int platformId)
        {
            platformId = GivenPlatformFolder(platformKey);
            GivenFiles($"{platformKey}/{UnknownPlaylist}");

            return GivenGame("Final Fantasy VII", 1997, platformId);
        }

        // An index names the .bin file that has its name
        private static void WriteGame(string folder, params string[] files)
        {
            foreach (var file in files)
            {
                var track = Path.GetFileNameWithoutExtension(file) + ".bin";

                Write(Path.Combine(folder, file), Path.GetExtension(file) switch
                {
                    ".cue" => $"FILE \"{track}\" BINARY\r\n  TRACK 01 MODE2/2352\r\n    INDEX 01 00:00:00\r\n",
                    ".gdi" => $"3\n1 0 4 2352 \"{track}\" 0\n2 600 0 2352 {track} 0\n",
                    _ => file
                });
            }
        }

        private static void WriteBytes(string folder, string file, byte[] bytes)
        {
            Directory.CreateDirectory(folder);
            File.WriteAllBytes(Path.Combine(folder, file), bytes);
        }

        private static Dictionary<string, string> Read(string folder)
        {
            return GetFiles(folder).ToDictionary(file => file, file => Convert.ToBase64String(File.ReadAllBytes(Path.Combine(folder, file))));
        }

        private static Dictionary<string, string> With(Dictionary<string, string> files, string name, byte[] bytes)
        {
            return new Dictionary<string, string>(files) { [name] = Convert.ToBase64String(bytes) };
        }

        private ImportResult ImportGame(Game game, int platformId, Import import = Import.Move)
        {
            Mocker.GetMock<IConfigService>().SetupGet(s => s.CopyUsingHardlinks).Returns(import == Import.HardLink);

            var content = GetContent(game, platformId);

            content.Game = game;

            var decision = Mocker.Resolve<IMakeImportDecision>().GetDecision(new LocalContent { Game = game, Contents = [content], Path = _download }, null);

            return Subject.Import([decision], true, null, import == Import.Move ? ImportMode.Move : ImportMode.Copy).Single();
        }

        private void Rename(ContentFile file)
        {
            Mocker.Resolve<RenameContentFileService>().Execute(new RenameFilesCommand(file.GameId, [file.Id]));
        }

        private void VerifyElements(string platformKey, params string[] names)
        {
            Directory.GetFileSystemEntries(GetPath(platformKey)).Select(Path.GetFileName).Should().BeEquivalentTo(names.Append("Tunic (2022).m3u"));
            File.ReadAllText(GetPath($"{platformKey}/{UnknownPlaylist}")).Should().Be("Tunic.m3u");
        }

        private void VerifySource(Import import, Dictionary<string, string> files)
        {
            if (import == Import.Move)
            {
                Directory.Exists(_download).Should().BeFalse();
            }
            else
            {
                Read(_download).Should().BeEquivalentTo(files);
            }
        }

        [TestCase("ps1", "ff7 (Disc 1).cue|ff7 (Disc 2).cue", "ff7 (Disc 2).cue", "ff7 (Disc 2).bin", "ff7 (Disc 1).cue", "ff7 (Disc 1).bin")]
        [TestCase("ps1", "a-CD1.chd|b_cd2.chd|c.disk3.chd|d DISC 4.pbp", "a-CD1.chd", "b_cd2.chd", "c.disk3.chd", "d DISC 4.pbp", "a.nfo", "cover.jpg")]
        [TestCase("ps2", "Pok\u00e9mon (Disc 1).iso|Pok\u00e9mon (Disc 2).iso", "Pok\u00e9mon (Disc 1).iso", "Pok\u00e9mon (Disc 2).iso")]
        [TestCase("gamecube", "a (Disc 1 of 2).iso|a (Disc 2 of 2).rvz", "a (Disc 2 of 2).rvz", "a (Disc 1 of 2).iso", "._a (Disc 1 of 2).iso")]
        [TestCase("dreamcast", "CD1/disc.gdi|CD2/disc.gdi", "CD1/disc.gdi", "CD1/disc.bin", "CD2/disc.gdi", "CD2/disc.bin")]
        public void should_write_the_playlist_of_a_game_on_several_discs(string platformKey, string discs, params string[] files)
        {
            var game = GivenGameOn(platformKey, out var platformId);

            WriteGame(_download, files);

            var expectedFiles = With(Read(_download), Name + ".m3u", Encoding.UTF8.GetBytes(discs.Replace('|', '\n') + "\n"));

            ImportGame(game, platformId).Result.Should().Be(ImportResultType.Imported);

            VerifyElements(platformKey, Name + ".m3u");
            Read(GetPath($"{platformKey}/{Name}.m3u")).Should().BeEquivalentTo(expectedFiles);
            GetLinkedName(game, platformId).Should().Be(Name + ".m3u");
        }

        [Test]
        public void should_order_the_discs_by_number()
        {
            var game = GivenGameOn("ps1", out var platformId);
            var discs = Enumerable.Range(1, 10).Select(number => $"ff7 (Disc {number}).chd").ToArray();

            WriteGame(_download, discs);
            ImportGame(game, platformId);

            File.ReadAllLines(GetPath($"ps1/{Name}.m3u/{Name}.m3u")).Should().Equal(discs);
        }

        [Test]
        public void should_leave_the_download_as_it_is_when_a_playlist_is_written([Values] Import import)
        {
            var game = GivenGameOn("ps1", out var platformId);

            WriteGame(_download, TwoDiscs);

            var files = Read(_download);

            ImportGame(game, platformId, import).Result.Should().Be(ImportResultType.Imported);

            Read(GetPath($"ps1/{Name}.m3u")).Should().BeEquivalentTo(With(files, Name + ".m3u", TwoDiscsPlaylist));
            VerifySource(import, files);
        }

        [Test]
        public void should_only_rename_the_playlist_of_the_release([Values] Import import)
        {
            var game = GivenGameOn("ps1", out var platformId);

            WriteGame(_download, TwoDiscs);

            var expectedFiles = With(Read(_download), Name + ".m3u", ReleasePlaylist);

            WriteBytes(_download, "ff7.M3U", ReleasePlaylist);

            var files = Read(_download);

            ImportGame(game, platformId, import).Result.Should().Be(ImportResultType.Imported);

            VerifyElements("ps1", Name + ".m3u");
            Read(GetPath($"ps1/{Name}.m3u")).Should().BeEquivalentTo(expectedFiles);
            VerifySource(import, files);

            if (import == Import.HardLink)
            {
                // Both names are the same file: writing one would have changed the other
                File.WriteAllText(GetPath($"ps1/{Name}.m3u/{Name}.m3u"), "written");
                File.ReadAllText(Path.Combine(_download, "ff7.M3U")).Should().Be("written");
            }
        }

        [TestCase("ps1", "a.cue", "a.bin", TestName = "one_disc")]
        [TestCase("ps1", "a.chd", "b.chd", TestName = "no_number")]
        [TestCase("ps1", "a (Disc 1) (USA).chd", "a (Disc 1) (Europe).chd", TestName = "same_number")]
        [TestCase("ps1", "a (Disc 2).chd", "a (Disc 3).chd", TestName = "first_disc_missing")]
        [TestCase("ps1", "a (Disc 1).chd", "a (Disc 3).chd", TestName = "middle_disc_missing")]
        [TestCase("ps1", "a (Disc 1 of 3).chd", "a (Disc 2 of 3).chd", TestName = "last_disc_missing")]
        [TestCase("ps1", "a (Disc 1).chd", "a (Disc 2).chd", "bonus.chd", TestName = "disc_without_number")]
        [TestCase("ps1", "a (Disc 1).cue", "a (Disc 1).bin", "a (Disc 1).chd", "a (Disc 2).chd", TestName = "disc_in_two_formats")]
        [TestCase("ps1", "a (Disc 1).bin", "a (Disc 2).bin", TestName = "tracks_without_index")]
        [TestCase("ps1", "a (Disc 1).cue", "a (Disc 1).bin", "a (Disc 2).cue", TestName = "track_missing")]
        [TestCase("ps1", "a (Disc 1).chd", "a (Disc 2).chd", "a (Disc 3).iso", TestName = "disc_in_an_unknown_format")]
        [TestCase("ps1", "CD1/a disc2.chd", "CD2/a disc1.chd", TestName = "two_numbers")]
        [TestCase("ps1", "#a (Disc 1).chd", "#a (Disc 2).chd", TestName = "name_read_as_a_comment")]
        [TestCase("ps2", "a (Disc 1).cue", "a (Disc 1).bin", "a (Disc 2).cue", "a (Disc 2).bin", TestName = "index_that_the_platform_does_not_read")]
        [TestCase("xbox", "a (Disc 1).iso", "a (Disc 2).iso", TestName = "platform_without_playlists")]
        [TestCase("ps3", "disc/PS3_GAME/PARAM.SFO", TestName = "ps3_disc_in_a_subfolder")]
        [TestCase("ps3", "a.pkg", "a.rap", TestName = "ps3_package")]
        public void should_keep_a_simple_folder(string platformKey, params string[] files)
        {
            WriteGame(_download, files);
            VerifySimpleFolder(platformKey);
        }

        private void VerifySimpleFolder(string platformKey)
        {
            var game = GivenGameOn(platformKey, out var platformId);
            var expectedFiles = Read(_download);

            ImportGame(game, platformId).Result.Should().Be(ImportResultType.Imported);

            VerifyElements(platformKey, Name);
            Read(GetPath($"{platformKey}/{Name}")).Should().BeEquivalentTo(expectedFiles);
        }

        [TestCase("ff7 (Disc 1).cue\nff7 (Disc 3).cue", TestName = "disc_missing")]
        [TestCase("ff7 (Disc 1).cue\n../FF7-RELEASE/ff7 (Disc 2).cue", TestName = "entry_outside")]
        [TestCase("track 1.mp3\ntrack 2.mp3", TestName = "soundtrack")]
        [TestCase("ff7 (Disc 1).cue\nff7 (Disc 1).cue", TestName = "one_disc_twice")]
        [TestCase("ff7 (Disc 1).cue\nff7.m3u", TestName = "names_itself")]
        [TestCase("", TestName = "empty_playlist")]
        public void should_leave_a_playlist_that_is_not_the_one_of_the_discs(string text)
        {
            WriteGame(_download, [.. TwoDiscs, "track 1.mp3", "track 2.mp3"]);
            Write(Path.Combine(_download, "ff7.m3u"), text);
            VerifySimpleFolder("ps1");
        }

        [Test]
        public void should_leave_a_playlist_in_another_encoding()
        {
            WriteGame(_download, "\u00e9 (Disc 1).chd", "\u00e9 (Disc 2).chd");
            WriteBytes(_download, "ff7.m3u", Encoding.Latin1.GetBytes("\u00e9 (Disc 1).chd\n\u00e9 (Disc 2).chd\n"));
            VerifySimpleFolder("ps1");
        }

        [TestCase("ff7.m3u", "another.m3u")]
        [TestCase("discs/ff7.m3u")]
        public void should_leave_several_playlists_or_one_in_a_subfolder(params string[] playlists)
        {
            WriteGame(_download, TwoDiscs);
            playlists.ToList().ForEach(playlist => Write(Path.Combine(_download, playlist), "ff7 (Disc 1).cue\nff7 (Disc 2).cue\n"));
            VerifySimpleFolder("ps1");
        }

        [TestCase(".m3u")]
        [TestCase(".cue")]
        public void should_keep_a_simple_folder_when_a_file_cannot_be_read(string extension)
        {
            WriteGame(_download, TwoDiscs);

            if (extension == ".m3u")
            {
                WriteBytes(_download, "ff7.m3u", TwoDiscsPlaylist);
            }

            _unreadableExtension = extension;

            VerifySimpleFolder("ps1");
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_give_its_suffix_to_a_ps3_folder([Values] Import import)
        {
            var game = GivenGameOn("ps3", out var platformId);

            WriteGame(_download, "PS3_DISC.SFB", "PS3_GAME/PARAM.SFO", "PS3_GAME/USRDIR/EBOOT.BIN");

            var files = Read(_download);

            ImportGame(game, platformId, import).Result.Should().Be(ImportResultType.Imported);

            VerifyElements("ps3", Name + ".ps3");
            Read(GetPath($"ps3/{Name}.ps3")).Should().BeEquivalentTo(files);
            VerifySource(import, files);
        }

        // Without its suffix, macOS no longer takes the folder for an application
        [Test]
        public void should_keep_the_suffix_of_a_mac_application([Values] Import import)
        {
            _download = Path.Combine(Downloads, "FF7.app");

            var game = GivenGameOn("mac", out var platformId);

            WriteGame(_download, "Contents/Info.plist", "Contents/MacOS/FF7");

            var files = Read(_download);

            ImportGame(game, platformId, import).Result.Should().Be(ImportResultType.Imported);

            VerifyElements("mac", Name + ".app");
            Read(GetPath($"mac/{Name}.app")).Should().BeEquivalentTo(files);
            VerifySource(import, files);
        }

        [Test]
        public void should_replace_a_game_by_one_with_another_layout([Values] bool hadSeveralDiscs, [Values] bool hasSeveralDiscs)
        {
            var game = GivenGameOn("ps1", out var platformId);
            var oldName = hadSeveralDiscs ? Name + ".m3u" : Name + ".chd";
            var newName = hasSeveralDiscs ? Name + ".m3u" : Name + ".chd";

            GivenFiles(hadSeveralDiscs ? [$"ps1/{oldName}/{oldName}", $"ps1/{oldName}/old.chd"] : [$"ps1/{oldName}"]);
            GivenLinked(game, "ps1/" + oldName, hadSeveralDiscs);
            WriteGame(_download, hasSeveralDiscs ? TwoDiscs : ["ff7.chd"]);

            ImportGame(game, platformId).Result.Should().Be(ImportResultType.Imported);

            VerifyElements("ps1", newName);
            GetLinkedName(game, platformId).Should().Be(newName);
            BinFiles.Should().BeEquivalentTo(hadSeveralDiscs ? [$"{oldName}/{oldName}", $"{oldName}/old.chd"] : [oldName]);

            if (hasSeveralDiscs)
            {
                File.ReadAllBytes(GetPath($"ps1/{newName}/{newName}")).Should().Equal(TwoDiscsPlaylist);
            }
        }

        // With and without its suffix, a folder is the same game
        [TestCase("Final Fantasy VII (1997)/another.chd", true)]
        [TestCase("Final Fantasy VII (1997).chd", true)]
        [TestCase("Final Fantasy VII (1997).m3u/another.chd", false)]
        public void should_refuse_a_name_that_is_taken_with_another_suffix(string otherElement, bool hasSeveralDiscs)
        {
            var game = GivenGameOn("ps1", out var platformId);

            GivenFiles("ps1/" + otherElement);
            WriteGame(_download, hasSeveralDiscs ? TwoDiscs : ["a.chd", "b.chd"]);

            var files = Read(_download);
            var libraryFiles = LibraryFiles;

            ImportGame(game, platformId).Result.Should().NotBe(ImportResultType.Imported);

            LibraryFiles.Should().BeEquivalentTo(libraryFiles);
            Read(_download).Should().BeEquivalentTo(files);
            ExceptionVerification.ExpectedWarns(1);
        }

        // Each change on the disk fails in turn. After the last one, nothing fails.
        [Test]
        public void should_keep_both_games_as_they_were_when_any_step_fails([Range(1, 17)] int step, [Values] Import import, [Values] bool hasPlaylist)
        {
            var game = GivenGameOn("ps1", out var platformId);

            GivenFiles("ps1/ff7-old.chd");
            GivenLinked(game, "ps1/ff7-old.chd");
            WriteGame(_download, TwoDiscs);

            if (hasPlaylist)
            {
                WriteBytes(_download, "ff7.m3u", ReleasePlaylist);
            }

            var files = Read(_download);

            _failingChange = step;

            var isImported = ImportGame(game, platformId, import).Result == ImportResultType.Imported;

            if (isImported)
            {
                GetLinkedName(game, platformId).Should().Be(Name + ".m3u");
                File.ReadAllBytes(GetPath($"ps1/{Name}.m3u/{Name}.m3u")).Should().Equal(hasPlaylist ? ReleasePlaylist : TwoDiscsPlaylist);
                BinFiles.Should().Equal("ff7-old.chd");
            }
            else
            {
                GetLinkedName(game, platformId).Should().Be("ff7-old.chd");
                File.ReadAllText(GetPath("ps1/ff7-old.chd")).Should().Be("ff7-old.chd");
                Directory.Exists(GetPath($"ps1/{Name}.m3u")).Should().BeFalse();
            }

            if (!isImported || import != Import.Move)
            {
                Read(_download).Should().BeEquivalentTo(files);
            }

            if (step == 17)
            {
                _changes.Should().BeLessThan(step);
                isImported.Should().BeTrue();
            }

            ExceptionVerification.IgnoreWarns();
            ExceptionVerification.IgnoreErrors();
        }

        [Test]
        public void should_rename_the_playlist_with_its_folder_and_leave_the_other_files()
        {
            var game = GivenGameOn("ps1", out var platformId);
            var folder = GetPath("ps1/FF7.m3u");

            // The second one belongs to the user, and the first one is not checked: its folder is already shown as one game
            WriteGame(folder, "a.chd", "bonus.m3u", "FF7.txt");

            var expectedFiles = With(Read(folder), Name + ".m3u", ReleasePlaylist);

            WriteBytes(folder, "FF7.m3u", ReleasePlaylist);
            Rename(GivenLinked(game, "ps1/FF7.m3u", true));

            VerifyElements("ps1", Name + ".m3u");
            Read(GetPath($"ps1/{Name}.m3u")).Should().BeEquivalentTo(expectedFiles);
            GetLinkedName(game, platformId).Should().Be(Name + ".m3u");
        }

        [TestCase("FF7")]
        [TestCase(Name + ".m3u")]
        public void should_write_the_missing_playlist_when_a_game_is_renamed(string name)
        {
            var game = GivenGameOn("ps1", out var platformId);

            WriteGame(GetPath("ps1/" + name), TwoDiscs);

            var expectedFiles = With(Read(GetPath("ps1/" + name)), Name + ".m3u", TwoDiscsPlaylist);

            Rename(GivenLinked(game, "ps1/" + name, true));

            VerifyElements("ps1", Name + ".m3u");
            Read(GetPath($"ps1/{Name}.m3u")).Should().BeEquivalentTo(expectedFiles);
            GetLinkedName(game, platformId).Should().Be(Name + ".m3u");
        }

        [Test]
        public void should_change_nothing_when_a_game_already_has_its_name()
        {
            var game = GivenGameOn("ps1", out _);

            GivenFiles($"ps1/{Name}.m3u/{Name}.m3u", $"ps1/{Name}.m3u/a.chd");
            Rename(GivenLinked(game, $"ps1/{Name}.m3u", true));

            _changes.Should().Be(0);
        }

        // A file of the user has the name that the playlist would take
        [Test]
        public void should_not_rename_a_playlist_over_another_file()
        {
            var game = GivenGameOn("ps1", out var platformId);

            GivenFiles("ps1/FF7.m3u/FF7.m3u", $"ps1/FF7.m3u/{Name}.m3u", "ps1/FF7.m3u/a.chd");

            var files = Read(Library);

            Rename(GivenLinked(game, "ps1/FF7.m3u", true));

            Read(Library).Should().BeEquivalentTo(files);
            GetLinkedName(game, platformId).Should().Be("FF7.m3u");
            ExceptionVerification.IgnoreWarns();
        }

        [TestCase("mac", "FF7.app", Name + ".app")]
        [TestCase("mac", "FF7", Name)]
        [TestCase("linux", "FF7.app", Name)]
        public void should_only_keep_the_suffix_of_a_renamed_application_on_mac(string platformKey, string folder, string expected)
        {
            var game = GivenGameOn(platformKey, out var platformId);

            GivenFiles($"{platformKey}/{folder}/Contents/Info.plist", $"{platformKey}/{folder}/Contents/MacOS/FF7");
            Rename(GivenLinked(game, $"{platformKey}/{folder}", true));

            VerifyElements(platformKey, expected);
            GetLinkedName(game, platformId).Should().Be(expected);
        }

        [Test]
        public void should_keep_the_suffix_of_a_renamed_ps3_folder()
        {
            var game = GivenGameOn("ps3", out var platformId);

            GivenFiles("ps3/FF7.ps3/PS3_GAME/PARAM.SFO");
            Rename(GivenLinked(game, "ps3/FF7.ps3", true));

            VerifyElements("ps3", Name + ".ps3");
            GetLinkedName(game, platformId).Should().Be(Name + ".ps3");
        }

        // Each change on the disk fails in turn. After the last one, nothing fails.
        [Test]
        public void should_keep_a_complete_game_when_any_step_of_a_rename_fails([Range(1, 9)] int step, [Values] bool hasPlaylist)
        {
            var file = GivenGameToRename("FF7", hasPlaylist, out var game);
            var files = Read(GetPath("ps1/FF7"));

            _failingChange = step;
            Rename(file);

            var name = GetLinkedName(game, file.PlatformId);

            // As it was, or as it should be: nothing between the two
            name.Should().BeOneOf("FF7", Name + ".m3u");
            VerifyOnlyGame(name, name == "FF7" ? files : WithFinalPlaylist(files, hasPlaylist));

            if (step == 9)
            {
                _changes.Should().BeLessThan(step);
                name.Should().Be(Name + ".m3u");
            }

            _failingChange = 0;
            Scan(game);

            VerifyElements("ps1", name);
            GetLinkedName(game, file.PlatformId).Should().Be(name);

            ExceptionVerification.IgnoreWarns();
            ExceptionVerification.IgnoreErrors();
        }

        // As a power cut, before the row has the new name. The second name only changes its case.
        [Test]
        public void should_keep_the_link_of_a_game_when_everything_stops_during_its_rename([Range(1, 9)] int step, [Values("FF7", "final fantasy vii (1997).m3u")] string oldName, [Values] bool hasPlaylist)
        {
            var file = GivenGameToRename(oldName, hasPlaylist, out var game);
            var files = Read(GetPath("ps1/" + oldName));

            _failingChange = step;
            _isCut = true;
            Rename(file);

            _failingChange = 0;
            _isCut = false;
            Mocker.Resolve<IMediaFileRepository>().Update(file);
            Mocker.SetConstant<IDiskElementTransferService>(new DiskElementTransferService(Mocker.Resolve<IDiskProvider>(), Mocker.Resolve<IDiskTransferService>(), TestLogger));
            Scan(game);

            var name = GetLinkedName(game, file.PlatformId);

            name.Should().NotBeNull();
            VerifyElements("ps1", Directory.GetDirectories(GetPath("ps1")).Select(Path.GetFileName).Single(folder => folder.Equals(name, DiskProviderBase.PathStringComparison)));
            Read(GetPath("ps1/" + name)).Should().Match<Dictionary<string, string>>(actual => IsSame(actual, files) || IsSame(actual, WithFinalPlaylist(files, hasPlaylist)));

            Rename(Files.Single(f => f.GameId == game.Id));

            VerifyElements("ps1", Name + ".m3u");
            VerifyOnlyGame(Name + ".m3u", WithFinalPlaylist(files, hasPlaylist));
            GetLinkedName(game, file.PlatformId).Should().Be(Name + ".m3u");

            ExceptionVerification.IgnoreWarns();
            ExceptionVerification.IgnoreErrors();
        }

        private ContentFile GivenGameToRename(string name, bool hasPlaylist, out Game game)
        {
            game = GivenGameOn("ps1", out _);

            WriteGame(GetPath("ps1/" + name), TwoDiscs);

            if (hasPlaylist)
            {
                WriteBytes(GetPath("ps1/" + name), "ff7.m3u", ReleasePlaylist);
            }

            return GivenLinked(game, "ps1/" + name, true);
        }

        private static Dictionary<string, string> WithFinalPlaylist(Dictionary<string, string> files, bool hasPlaylist)
        {
            var finalFiles = With(files, Name + ".m3u", hasPlaylist ? ReleasePlaylist : TwoDiscsPlaylist);

            finalFiles.Remove("ff7.m3u");

            return finalFiles;
        }

        private static bool IsSame(Dictionary<string, string> files, Dictionary<string, string> otherFiles)
        {
            return files.Count == otherFiles.Count && !files.Except(otherFiles).Any();
        }

        // No other file than those of this game, and the one that GameARR does not know
        private void VerifyOnlyGame(string name, Dictionary<string, string> files)
        {
            Read(GetPath("ps1/" + name)).Should().BeEquivalentTo(files);
            GetFiles(GetPath("ps1")).Should().HaveCount(files.Count + 1);
        }

        private void Scan(Game game)
        {
            Mocker.SetConstant<IMediaFileTableCleanupService>(Mocker.Resolve<MediaFileTableCleanupService>());
            Mocker.SetConstant<IAbandonedElementService>(Mocker.Resolve<AbandonedElementService>());
            Mocker.Resolve<DiskScanService>().Scan([game]);
        }

        [Test]
        public void should_show_the_suffix_before_a_rename([Values] bool isOnDisk)
        {
            var game = GivenGameOn("ps1", out _);

            if (isOnDisk)
            {
                WriteGame(GetPath("ps1/FF7.m3u"), TwoDiscs);
            }

            GivenLinked(game, "ps1/FF7.m3u", true);

            Mocker.Resolve<RenameContentFileService>().GetRenamePreviews(game.Id).Should().ContainSingle().Which.NewPath.Should().Be(Name + ".m3u");
            _changes.Should().Be(0);
        }

        // The script moves the folder, and leaves the rest to GameARR
        [Test]
        public void should_write_the_playlist_when_the_script_asks_for_a_rename()
        {
            var game = GivenGameOn("ps1", out var platformId);

            WriteGame(_download, TwoDiscs);
            Mocker.GetMock<IConfigService>().SetupGet(s => s.UseScriptImport).Returns(true);
            Mocker.GetMock<ITagRepository>().Setup(s => s.GetTags(It.IsAny<HashSet<int>>())).Returns([]);
            Mocker.GetMock<IProcessProvider>()
                  .Setup(s => s.StartAndCapture(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<StringDictionary>()))
                  .Returns<string, string, StringDictionary>((_, _, variables) =>
                  {
                      Directory.Move(variables["GameARR_SourcePath"], variables["GameARR_DestinationPath"]);

                      return new ProcessOutput { Lines = [new ProcessOutputLine(ProcessOutputLevel.Standard, "[MoveStatus] RenameRequested")] };
                  });

            ImportGame(game, platformId).Result.Should().Be(ImportResultType.Imported);

            VerifyElements("ps1", Name + ".m3u");
            File.ReadAllBytes(GetPath($"ps1/{Name}.m3u/{Name}.m3u")).Should().Equal(TwoDiscsPlaylist);
        }
    }
}
