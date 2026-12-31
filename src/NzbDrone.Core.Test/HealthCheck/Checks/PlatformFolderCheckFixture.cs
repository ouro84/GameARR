using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Common.EnvironmentInfo;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.HealthCheck;
using NzbDrone.Core.HealthCheck.Checks;
using NzbDrone.Core.Localization;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.HealthCheck.Checks
{
    [TestFixture]
    public class PlatformFolderCheckFixture : CoreTest<PlatformFolderCheck>
    {
        private readonly string _platformFolder = @"D:\Jeux\snes".AsOsAgnostic();

        [SetUp]
        public void Setup()
        {
            GivenPlatformFolders(_platformFolder);
            GivenGames();

            Mocker.GetMock<IDiskProvider>().Setup(s => s.FolderExists(_platformFolder)).Returns(true);

            Mocker.GetMock<ILocalizationService>()
                  .Setup(s => s.GetLocalizedString(It.IsAny<string>(), It.IsAny<Dictionary<string, object>>()))
                  .Returns<string, Dictionary<string, object>>((key, tokens) => string.Join(" ", tokens.Values.Prepend(key)));
        }

        private void GivenGames(params string[] paths)
        {
            Mocker.GetMock<IGameService>()
                  .Setup(s => s.GetAllGamePaths())
                  .Returns(paths.Select((path, index) => (path, index)).ToDictionary(g => g.index + 1, g => g.path.AsOsAgnostic()));

            Mocker.GetMock<IMediaFileService>().Setup(s => s.GetFilesByGame(It.IsAny<int>())).Returns([]);
        }

        private void GivenEmptyFolder()
        {
            Mocker.GetMock<IDiskProvider>().Setup(s => s.FolderEmpty(_platformFolder)).Returns(true);
        }

        private void AssertError(HealthCheckReason reason)
        {
            var check = Subject.Check();

            check.ShouldBeError();
            check.Reason.Should().Be(reason);
            check.Message.Should().Contain(_platformFolder);
        }

        [Test]
        public void should_return_ok_if_no_folder_is_chosen()
        {
            GivenPlatformFolders();

            Subject.Check().ShouldBeOk();
        }

        [Test]
        public void should_return_ok_if_the_folder_exists()
        {
            Subject.Check().ShouldBeOk();
        }

        [Test]
        public void should_return_error_if_the_folder_is_missing()
        {
            Mocker.GetMock<IDiskProvider>().Setup(s => s.FolderExists(_platformFolder)).Returns(false);

            AssertError(HealthCheckReason.PlatformFolderMissing);
        }

        [Test]
        public void should_return_error_if_the_folder_is_for_another_os()
        {
            var path = OsInfo.IsWindows ? "/jeux/snes" : @"D:\Jeux\snes";

            GivenPlatformFolders(path);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.FolderExists(path)).Returns(true);

            Subject.Check().Reason.Should().Be(HealthCheckReason.PlatformFolderMissing);
        }

        [Test]
        public void should_return_error_if_the_folder_is_empty_but_holds_games()
        {
            GivenEmptyFolder();
            GivenGames(@"D:\Jeux\snes\Chrono Trigger");
            Mocker.GetMock<IMediaFileService>().Setup(s => s.GetFilesByGame(1)).Returns([new ContentFile()]);

            AssertError(HealthCheckReason.PlatformFolderUnplugged);
        }

        [Test]
        public void should_return_ok_if_the_folder_is_empty_and_holds_no_game()
        {
            GivenEmptyFolder();
            GivenGames(@"D:\Jeux\snes\Chrono Trigger", @"D:\Jeux\snes2\Hades");
            Mocker.GetMock<IMediaFileService>().Setup(s => s.GetFilesByGame(2)).Returns([new ContentFile()]);

            Subject.Check().ShouldBeOk();
        }

        [TestCase(@"D:\Jeux")]
        [TestCase(@"D:\Jeux\snes")]
        [TestCase(@"D:\Jeux\snes\Corbeille")]
        public void should_return_error_if_the_recycling_bin_overlaps_the_folder(string recycleBin)
        {
            Mocker.GetMock<IConfigService>().SetupGet(s => s.RecycleBin).Returns(recycleBin.AsOsAgnostic());

            AssertError(HealthCheckReason.PlatformFolderConflict);
        }
    }
}
