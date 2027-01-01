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
using NzbDrone.Core.Platforms;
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

            Mocker.GetMock<IDiskProvider>().Setup(s => s.FolderExists(_platformFolder)).Returns(true);

            GivenMonitoredPlatforms();

            Mocker.GetMock<ILocalizationService>()
                  .Setup(s => s.GetLocalizedString(It.IsAny<string>(), It.IsAny<Dictionary<string, object>>()))
                  .Returns<string, Dictionary<string, object>>((key, tokens) => string.Join(" ", tokens.Values.Prepend(key)));
        }

        private void GivenMonitoredPlatforms(params int[] ids)
        {
            Mocker.GetMock<IContentService>().Setup(s => s.GetMonitoredPlatformIds()).Returns(ids.ToList());
            Mocker.GetMock<IPlatformService>().Setup(s => s.GetById(It.IsAny<int>())).Returns<int>(id => new Platform { Id = id, Name = $"Platform {id}" });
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
        public void should_return_ok_if_the_monitored_platform_has_a_folder()
        {
            GivenMonitoredPlatforms(1);

            Subject.Check().ShouldBeOk();
        }

        [Test]
        public void should_return_warning_if_a_monitored_platform_has_no_folder()
        {
            GivenMonitoredPlatforms(1, 3, 2);

            var check = Subject.Check();

            check.ShouldBeWarning();
            check.Reason.Should().Be(HealthCheckReason.PlatformFolderNotSet);
            check.Message.Should().EndWith("Platform 2, Platform 3");
        }

        [Test]
        public void should_return_the_error_of_a_folder_before_the_warning()
        {
            GivenMonitoredPlatforms(1, 2);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.FolderExists(_platformFolder)).Returns(false);

            AssertError(HealthCheckReason.PlatformFolderMissing);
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
            Mocker.GetMock<IMediaFileRepository>().Setup(s => s.GetFilesByPlatform(1)).Returns([new ContentFile()]);

            AssertError(HealthCheckReason.PlatformFolderUnplugged);
        }

        [Test]
        public void should_return_ok_if_the_folder_is_empty_and_holds_no_game()
        {
            GivenEmptyFolder();
            Mocker.GetMock<IMediaFileRepository>().Setup(s => s.GetFilesByPlatform(2)).Returns([new ContentFile()]);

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
