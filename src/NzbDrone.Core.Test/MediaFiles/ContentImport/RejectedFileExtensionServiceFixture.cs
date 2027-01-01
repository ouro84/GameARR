using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.MediaFiles.ContentImport;
using NzbDrone.Core.Platforms;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.MediaFiles.ContentImport
{
    [TestFixture]
    public class RejectedFileExtensionServiceFixture : CoreTest<RejectedFileExtensionService>
    {
        private void GivenUserRejectedExtensions(string extensions)
        {
            Mocker.GetMock<IConfigService>()
                  .SetupGet(s => s.UserRejectedExtensions)
                  .Returns(extensions);
        }

        [Test]
        public void should_not_return_rejection_for_media_files()
        {
            Subject.GetRejection(new[] { @"C:\Test\Droned.S01E01.mkv", @"C:\Test\Droned.S01E01.srt" }).Should().BeNull();
        }

        [Test]
        public void should_not_return_rejection_for_files_without_an_extension()
        {
            Subject.GetRejection(new[] { @"C:\Test\Droned.S01E01" }).Should().BeNull();
        }

        [Test]
        public void should_return_rejection_for_dangerous_file()
        {
            var rejection = Subject.GetRejection(new[] { @"C:\Test\Droned.S01E01.mkv", @"C:\Test\Droned.S01E01.lnk" });

            rejection.Should().NotBeNull();
            rejection.Reason.Should().Be(ImportRejectionReason.DangerousFile);
            rejection.Message.Should().Contain(".lnk");
        }

        [Test]
        public void should_return_rejection_for_executable_file()
        {
            var rejection = Subject.GetRejection(new[] { "Droned.S01E01/Droned.S01E01.bat" });

            rejection.Should().NotBeNull();
            rejection.Reason.Should().Be(ImportRejectionReason.ExecutableFile);
            rejection.Message.Should().Contain(".bat");
        }

        // A Mac or a Linux game may hold Windows programs: a game made with Mono, or run by Wine
        [TestCase("pc", "setup.exe")]
        [TestCase("pc", "Supraland-PLAZA/SETUP.EXE")]
        [TestCase("mac", "Game.app/Contents/Resources/Game.exe")]
        [TestCase("mac", "Game.dmg")]
        [TestCase("linux", "game/Game.exe")]
        [TestCase("linux", "Game.AppImage")]
        public void should_not_return_rejection_for_the_program_of_a_computer_game(string platformKey, string file)
        {
            Subject.GetRejection([file], new Platform { Key = platformKey }).Should().BeNull();
        }

        [TestCase("ps2")]
        [TestCase("switch")]
        public void should_return_rejection_for_a_program_in_a_console_game(string platformKey)
        {
            Subject.GetRejection(["setup.exe"], new Platform { Key = platformKey }).Reason.Should().Be(ImportRejectionReason.ExecutableFile);
        }

        [Test]
        public void should_return_rejection_for_a_program_when_the_platform_is_unknown()
        {
            Subject.GetRejection(["setup.exe"]).Reason.Should().Be(ImportRejectionReason.ExecutableFile);
        }

        [Test]
        public void should_return_rejection_for_the_other_extensions_in_a_computer_game([Values("pc", "mac", "linux")] string platformKey,
                                                                                        [Values("install.bat", "install.cmd", "install.sh", "setup.lnk", "setup.scr")] string file)
        {
            var reason = file.StartsWith("setup") ? ImportRejectionReason.DangerousFile : ImportRejectionReason.ExecutableFile;

            Subject.GetRejection([file], new Platform { Key = platformKey }).Reason.Should().Be(reason);
            Subject.GetRejection(["game.bin", file], new Platform { Key = platformKey }).Reason.Should().Be(reason);
        }

        [Test]
        public void should_let_the_user_reject_the_program_of_a_pc_game()
        {
            GivenUserRejectedExtensions("exe");

            Subject.GetRejection(["setup.exe"], new Platform { Key = "pc" }).Reason.Should().Be(ImportRejectionReason.UserRejectedExtension);
        }

        [TestCase("iso")]
        [TestCase(".iso")]
        [TestCase("mp3, iso")]
        public void should_return_rejection_for_user_defined_extension(string userRejectedExtensions)
        {
            GivenUserRejectedExtensions(userRejectedExtensions);

            var rejection = Subject.GetRejection(new[] { @"C:\Test\Droned.S01E01.ISO" });

            rejection.Should().NotBeNull();
            rejection.Reason.Should().Be(ImportRejectionReason.UserRejectedExtension);
            rejection.Message.Should().Contain(".ISO");
        }

        [Test]
        public void should_not_return_rejection_when_user_defined_extensions_are_not_configured()
        {
            GivenUserRejectedExtensions(null);

            Subject.GetRejection(new[] { @"C:\Test\Droned.S01E01.iso" }).Should().BeNull();
        }
    }
}
