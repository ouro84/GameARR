using System;
using System.Collections.Generic;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.Download;
using NzbDrone.Core.Download.Clients;
using NzbDrone.Core.HealthCheck;
using NzbDrone.Core.HealthCheck.Checks;
using NzbDrone.Core.Localization;
using NzbDrone.Core.RootFolders;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.HealthCheck.Checks
{
    [TestFixture]
    public class DownloadClientRootFolderCheckFixture : CoreTest<DownloadClientRootFolderCheck>
    {
        private readonly string _downloadRootPath = @"c:\Test".AsOsAgnostic();

        private DownloadClientInfo _clientStatus;
        private Mock<IDownloadClient> _downloadClient;

        private static Exception[] DownloadClientExceptions =
        {
            new DownloadClientUnavailableException("error"),
            new DownloadClientAuthenticationException("error"),
            new DownloadClientException("error")
        };

        [SetUp]
        public void Setup()
        {
            _clientStatus = new DownloadClientInfo
            {
                IsLocalhost = true,
                OutputRootFolders = new List<OsPath> { new OsPath(_downloadRootPath) }
            };

            _downloadClient = Mocker.GetMock<IDownloadClient>();
            _downloadClient.Setup(s => s.Definition)
                .Returns(new DownloadClientDefinition { Name = "Test" });

            _downloadClient.Setup(s => s.GetStatus())
                .Returns(_clientStatus);

            Mocker.GetMock<IProvideDownloadClient>()
                  .Setup(s => s.GetDownloadClients(It.IsAny<bool>()))
                  .Returns(new IDownloadClient[] { _downloadClient.Object });

            Mocker.GetMock<IDiskProvider>()
                .Setup(x => x.FolderExists(It.IsAny<string>()))
                .Returns(true);

            Mocker.GetMock<IDiskProvider>()
                  .Setup(x => x.FolderWritable(It.IsAny<string>()))
                  .Returns(true);

            Mocker.GetMock<ILocalizationService>()
                .Setup(s => s.GetLocalizedString(It.IsAny<string>(), It.IsAny<Dictionary<string, object>>()))
                .Returns<string, Dictionary<string, object>>((key, tokens) => $"{key} {string.Join(" ", tokens.Values)}");

            Mocker.GetMock<IRootFolderService>().Setup(s => s.All()).Returns([]);
        }

        [TestCase("c:\\Test")]
        [TestCase("c:\\")]
        public void should_return_warning_if_downloading_to_a_platform_folder(string platformFolder)
        {
            GivenPlatformFolders(platformFolder.AsOsAgnostic());

            var check = Subject.Check();

            check.ShouldBeWarning();
            check.Reason.Should().Be(HealthCheckReason.DownloadClientPlatformFolder);
            check.Message.Should().Be($"DownloadClientPlatformFolderHealthCheckMessage Test Platform 1 {platformFolder.AsOsAgnostic()}");
        }

        // A download named "snes" would be written in the folder of the Platform
        [TestCase("c:\\Test\\snes")]
        [TestCase("c:\\Test\\Jeux\\snes")]
        public void should_return_warning_if_downloading_to_a_folder_that_holds_a_platform_folder(string platformFolder)
        {
            GivenPlatformFolders(platformFolder.AsOsAgnostic());

            var check = Subject.Check();

            check.ShouldBeWarning();
            check.Reason.Should().Be(HealthCheckReason.DownloadClientPlatformFolder);
            check.Message.Should().Be($"DownloadClientHoldsPlatformFolderHealthCheckMessage Test {_downloadRootPath} Platform 1 {platformFolder.AsOsAgnostic()}");
        }

        [Test]
        public void should_check_every_folder_of_a_client()
        {
            _clientStatus.OutputRootFolders = [new OsPath(_downloadRootPath), new OsPath("d:\\Jeux\\snes\\Downloads".AsOsAgnostic())];
            GivenPlatformFolders("e:\\Jeux\\nes".AsOsAgnostic(), "d:\\Jeux\\snes".AsOsAgnostic());

            Subject.Check().ShouldBeWarning("Platform 2");
        }

        [TestCase("c:\\Tes")]
        [TestCase("c:\\Test2")]
        [TestCase("d:\\Test")]
        public void should_return_ok_if_not_downloading_to_a_platform_folder(string platformFolder)
        {
            GivenPlatformFolders(platformFolder.AsOsAgnostic());

            Subject.Check().ShouldBeOk();
        }

        [Test]
        [TestCaseSource(nameof(DownloadClientExceptions))]
        public void should_return_ok_if_client_throws_downloadclientexception(Exception ex)
        {
            _downloadClient.Setup(s => s.GetStatus())
                .Throws(ex);

            Subject.Check().ShouldBeOk();

            ExceptionVerification.ExpectedErrors(0);
        }
    }
}
