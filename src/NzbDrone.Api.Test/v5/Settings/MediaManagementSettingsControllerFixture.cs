using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using FluentValidation.Results;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Common.EnvironmentInfo;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Platforms;
using NzbDrone.Core.RootFolders;
using NzbDrone.Core.Tv;
using NzbDrone.Core.Validation;
using NzbDrone.Core.Validation.Paths;
using NzbDrone.Test.Common;
using Sonarr.Api.V5.Settings;

namespace NzbDrone.Api.Test.v5.Settings;

[TestFixture]
public class MediaManagementSettingsControllerFixture : TestBase
{
    public class TestMediaManagementSettingsController : MediaManagementSettingsController
    {
        public TestMediaManagementSettingsController(IConfigFileProvider configFileProvider,
            IConfigService configService,
            PathExistsValidator pathExistsValidator,
            FolderChmodValidator folderChmodValidator,
            FolderWritableValidator folderWritableValidator,
            GamePathValidator gamePathValidator,
            StartupFolderValidator startupFolderValidator,
            SystemFolderValidator systemFolderValidator,
            RootFolderAncestorValidator rootFolderAncestorValidator,
            RootFolderValidator rootFolderValidator,
            PlatformFolderOverlapValidator platformFolderOverlapValidator)
            : base(configFileProvider, configService, pathExistsValidator, folderChmodValidator, folderWritableValidator, gamePathValidator, startupFolderValidator, systemFolderValidator, rootFolderAncestorValidator, rootFolderValidator, platformFolderOverlapValidator)
        {
        }

        public ValidationResult ValidateShared(MediaManagementSettingsResource resource) => SharedValidator.Validate(resource);
    }

    [SetUp]
    public void Setup()
    {
        Mocker.GetMock<IGameService>().Setup(s => s.GetAllGamePaths()).Returns(new Dictionary<int, string>());
        Mocker.GetMock<IRootFolderService>().Setup(s => s.All()).Returns([new RootFolder { Path = @"D:\Jeux".AsOsAgnostic() }]);
        Mocker.GetMock<IAppFolderInfo>().SetupGet(s => s.StartUpFolder).Returns(@"C:\GameARR".AsOsAgnostic());
        Mocker.GetMock<IDiskProvider>().Setup(s => s.FolderExists(It.IsAny<string>())).Returns(true);
        Mocker.GetMock<IDiskProvider>().Setup(s => s.FolderWritable(It.IsAny<string>())).Returns(true);

        Mocker.GetMock<IPlatformService>()
            .Setup(s => s.GetFolders())
            .Returns([new PlatformFolder { PlatformId = 2, PlatformName = "SNES", Path = @"E:\Jeux\snes".AsOsAgnostic() }]);

        Mocker.SetConstant<IPlatformFolderService>(Mocker.Resolve<PlatformFolderService>());
    }

    private List<string> GetRecycleBinErrors(string path)
    {
        var resource = new MediaManagementSettingsResource { RecycleBin = path.AsOsAgnostic(), MinimumFreeSpaceWhenImporting = 100 };

        return Mocker.Resolve<TestMediaManagementSettingsController>()
            .ValidateShared(resource)
            .Errors
            .Where(e => e.PropertyName == "RecycleBin")
            .Select(e => e.ErrorMessage)
            .ToList();
    }

    [TestCase(@"E:\Jeux\snes", "the same as")]
    [TestCase(@"E:\Jeux\snes\Corbeille", "inside")]
    [TestCase(@"E:\Jeux", "a parent of")]
    [TestCase(@"E:\", "a parent of")]
    public void should_reject_a_recycling_bin_that_overlaps_a_platform_folder(string path, string relationship)
    {
        GetRecycleBinErrors(path).Should().Equal($"Path '{path.AsOsAgnostic()}' is {relationship} the folder of SNES: '{@"E:\Jeux\snes".AsOsAgnostic()}'");
    }

    // The settings already allow it inside a root folder
    [TestCase("")]
    [TestCase(@"E:\Corbeille")]
    [TestCase(@"E:\Jeux\snes2")]
    [TestCase(@"D:\Jeux\Corbeille")]
    public void should_accept_another_recycling_bin(string path)
    {
        GetRecycleBinErrors(path).Should().BeEmpty();
    }
}
