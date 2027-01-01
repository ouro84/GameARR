using System.Collections.Generic;
using System.IO;
using System.Linq;
using FluentAssertions;
using FluentValidation.Results;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Common.EnvironmentInfo;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Serializer;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Platforms;
using NzbDrone.Core.Profiles;
using NzbDrone.Core.Profiles.Preferences;
using NzbDrone.Core.Validation.Paths;
using NzbDrone.Test.Common;
using Sonarr.Api.V5.Platforms;
using Sonarr.Api.V5.Profiles;

namespace NzbDrone.Api.Test.v5.Platforms;

[TestFixture]
public class PlatformControllerFixture : TestBase
{
    private class TestPlatformController : PlatformController
    {
        public TestPlatformController(IPlatformService platformService,
            ICustomFormatService customFormatService,
            PlatformFolderValidator platformFolderValidator,
            PlatformFolderElementsValidator platformFolderElementsValidator,
            MappedNetworkDriveValidator mappedNetworkDriveValidator,
            PathExistsValidator pathExistsValidator,
            FolderWritableValidator folderWritableValidator)
            : base(platformService, customFormatService, platformFolderValidator, platformFolderElementsValidator, mappedNetworkDriveValidator, pathExistsValidator, folderWritableValidator)
        {
        }

        public ValidationResult ValidateShared(PlatformResource resource) => SharedValidator.Validate(resource);
    }

    private TestPlatformController _controller;
    private List<Platform> _platforms;
    private CustomFormat _customFormat;

    [SetUp]
    public void Setup()
    {
        _customFormat = new CustomFormat("Repack") { Id = 7 };
        _platforms = [GivenPlatform(1, "pc"), GivenPlatform(2, "ps2")];

        Mocker.GetMock<ICustomFormatService>().Setup(s => s.All()).Returns([_customFormat]);
        Mocker.GetMock<IPlatformService>().Setup(s => s.All()).Returns(_platforms);
        Mocker.GetMock<IPlatformService>().Setup(s => s.GetById(It.IsAny<int>())).Returns<int>(id => _platforms.Single(p => p.Id == id));

        Mocker.GetMock<IPlatformService>()
            .Setup(s => s.GetFolders())
            .Returns(() => _platforms.Where(p => p.Path != null).Select(p => new PlatformFolder { PlatformId = p.Id, PlatformName = p.Name, Path = p.Path }));

        Mocker.GetMock<IMediaFileRepository>().Setup(s => s.GetFilesByPlatform(It.IsAny<int>())).Returns([]);
        Mocker.GetMock<IConfigService>().SetupGet(s => s.RecycleBin).Returns(@"D:\Corbeille".AsOsAgnostic());
        Mocker.GetMock<IDiskProvider>().Setup(s => s.FolderExists(It.IsAny<string>())).Returns(true);
        Mocker.GetMock<IDiskProvider>().Setup(s => s.FolderWritable(It.IsAny<string>())).Returns(true);
        Mocker.SetConstant<IPlatformFolderService>(Mocker.Resolve<PlatformFolderService>());

        _controller = new TestPlatformController(Mocker.GetMock<IPlatformService>().Object,
            Mocker.GetMock<ICustomFormatService>().Object,
            Mocker.Resolve<PlatformFolderValidator>(),
            Mocker.Resolve<PlatformFolderElementsValidator>(),
            Mocker.Resolve<MappedNetworkDriveValidator>(),
            Mocker.Resolve<PathExistsValidator>(),
            Mocker.Resolve<FolderWritableValidator>())
        {
            Url = new Mock<IUrlHelper>().Object
        };
    }

    private Platform GivenPlatform(int id, string key)
    {
        var profile = PreferenceProfile.CreateDefault(PlatformCatalog.GetByKey(key));
        profile.CustomFormatItems = [new ProfileFormatItem { Format = _customFormat, Score = 10 }];

        return new Platform { Id = id, Key = key, Name = key, PreferenceProfile = profile };
    }

    private void AssertInvalid(PlatformResource resource, string property, string message)
    {
        var errors = _controller.ValidateShared(resource).Errors;

        errors.Select(e => (e.PropertyName, e.ErrorMessage)).Should().Equal(($"PreferenceProfile.{property}", message));
    }

    [Test]
    public void should_list_the_platforms_with_their_profile()
    {
        var resources = _controller.GetAll().Value;

        resources.Select(r => r.Key).Should().Equal("pc", "ps2");
        resources[1].PreferenceProfile.Languages.Take(2).Select(l => l.Language).Should().Equal(Language.French, Language.English);
        resources[1].PreferenceProfile.Regions.First().Region.Should().Be(Region.Europe);
        resources[1].PreferenceProfile.Formats.Should().NotBeEmpty();
        resources[1].PreferenceProfile.CustomFormatItems.Should().ContainSingle(i => i.Format == 7 && i.Name == "Repack" && i.Score == 10);
    }

    [TestCase(1)]
    [TestCase(2)]
    public void should_accept_the_default_profile(int id)
    {
        // The JSON trip is what the settings screen sends back
        var resource = STJson.Deserialize<PlatformResource>(STJson.ToJson(_platforms.Single(p => p.Id == id).ToResource()));

        _controller.ValidateShared(resource).Errors.Should().BeEmpty();
        resource.PreferenceProfile.ToModel().Should().BeEquivalentTo(_platforms.Single(p => p.Id == id).PreferenceProfile, o => o.Excluding(p => p.CustomFormatItems));
    }

    [Test]
    public void should_reject_a_platform_without_profile()
    {
        _controller.ValidateShared(new PlatformResource { Id = 2 }).Errors.Should().ContainSingle(e => e.PropertyName == "PreferenceProfile");
    }

    [Test]
    public void should_reject_a_profile_without_allowed_language()
    {
        var resource = _platforms[1].ToResource();
        resource.PreferenceProfile.Languages.ForEach(i => i.Allowed = false);

        AssertInvalid(resource, "Languages", "At least one language must be allowed");
    }

    [Test]
    public void should_reject_a_profile_without_allowed_region()
    {
        var resource = _platforms[1].ToResource();
        resource.PreferenceProfile.Regions.Clear();

        AssertInvalid(resource, "Regions", "At least one region must be allowed");
    }

    [Test]
    public void should_reject_a_profile_without_allowed_format()
    {
        var resource = _platforms[1].ToResource();
        resource.PreferenceProfile.Formats.ForEach(i => i.Allowed = false);

        AssertInvalid(resource, "Formats", "At least one format must be allowed");
    }

    [Test]
    public void should_reject_an_unknown_language()
    {
        var resource = _platforms[1].ToResource();
        resource.PreferenceProfile.Languages.Add(new PreferredLanguageResource { Language = Language.Unknown });

        AssertInvalid(resource, "Languages", "Contains an unknown language");
    }

    [Test]
    public void should_reject_an_unknown_region()
    {
        var resource = _platforms[1].ToResource();
        resource.PreferenceProfile.Regions.Add(new PreferredRegionResource { Region = Region.Unknown });

        AssertInvalid(resource, "Regions", "Contains an unknown region");
    }

    [Test]
    public void should_reject_a_format_of_another_platform()
    {
        var resource = _platforms[0].ToResource();
        resource.PreferenceProfile.Formats.Add(new PreferredFormatResource { Format = "ISO", Allowed = true });

        AssertInvalid(resource, "Formats", "Contains an unknown format");
    }

    [Test]
    public void should_reject_a_value_listed_twice()
    {
        var resource = _platforms[1].ToResource();
        resource.PreferenceProfile.Regions.Add(new PreferredRegionResource { Region = Region.Europe });

        AssertInvalid(resource, "Regions", "Contains the same region twice");
    }

    [Test]
    public void should_reject_a_profile_that_misses_a_custom_format()
    {
        var resource = _platforms[1].ToResource();
        resource.PreferenceProfile.CustomFormatItems.Clear();

        AssertInvalid(resource, "CustomFormatItems", "All Custom Formats and no extra ones need to be present inside your Profile! Try refreshing your browser.");
    }

    [Test]
    public void should_reject_a_minimum_score_that_no_release_can_reach()
    {
        var resource = _platforms[1].ToResource();
        resource.PreferenceProfile.MinCustomFormatScore = 11;

        AssertInvalid(resource, "MinCustomFormatScore", "Minimum Custom Format Score can never be satisfied");
    }

    [Test]
    public void should_update_only_the_profile()
    {
        var resource = _platforms[1].ToResource();
        resource.Key = "other";
        resource.Name = "Other";
        resource.PreferenceProfile.UpgradeAllowed = false;
        resource.PreferenceProfile.Languages.Reverse(0, 2);

        _controller.Update(resource).Result.Should().BeOfType<Accepted<PlatformResource>>();

        Mocker.GetMock<IPlatformService>().Verify(s => s.Update(It.Is<Platform>(p =>
            p.Id == 2 &&
            p.Key == "ps2" &&
            p.Name == "ps2" &&
            !p.PreferenceProfile.UpgradeAllowed &&
            p.PreferenceProfile.Languages[0].Value == Language.English)));
    }

    private PlatformResource GivenPath(string path)
    {
        var resource = _platforms[1].ToResource();
        resource.Path = path;

        return resource;
    }

    private void AssertInvalidPath(string path, string message)
    {
        var errors = _controller.ValidateShared(GivenPath(path)).Errors;

        errors.Select(e => e.PropertyName).Should().Equal("Path");
        errors.Single().ErrorMessage.Should().Contain(message);
    }

    [Test]
    public void should_give_the_folder_and_its_es_de_name()
    {
        _platforms[1].Path = @"D:\Jeux\ps2".AsOsAgnostic();
        _platforms.Add(GivenPlatform(3, "ps5"));

        var resources = _controller.GetAll().Value;

        resources.Select(r => r.Path).Should().Equal(null, @"D:\Jeux\ps2".AsOsAgnostic(), null);
        resources.Select(r => r.EsDeFolder).Should().Equal("windows", "ps2", null);
    }

    [Test]
    public void should_still_list_a_platform_that_left_the_catalog()
    {
        _platforms.Add(new Platform { Id = 3, Key = "gone", Name = "Gone", PreferenceProfile = _platforms[1].PreferenceProfile });

        _controller.GetAll().Value.Last().EsDeFolder.Should().BeNull();
    }

    [TestCase(@"D:\Jeux\ps2", @"D:\Jeux\ps2")]
    [TestCase(@"D:\Jeux\ps2\", @"D:\Jeux\ps2")]
    [TestCase(@"E:\", @"E:\")]
    public void should_store_the_folder(string path, string expected)
    {
        var resource = GivenPath(path.AsOsAgnostic());

        _controller.ValidateShared(resource).Errors.Should().BeEmpty();
        _controller.Update(resource);

        _platforms[1].Path.Should().Be(expected.AsOsAgnostic().GetCleanPath());
        Mocker.GetMock<IPlatformService>().Verify(s => s.Update(_platforms[1]), Times.Once());
    }

    [Test]
    public void should_leave_the_folder_as_it_is_when_the_request_does_not_give_it()
    {
        _platforms[1].Path = @"D:\Jeux\ps2".AsOsAgnostic();

        _controller.Update(GivenPath(null));

        _platforms[1].Path.Should().Be(@"D:\Jeux\ps2".AsOsAgnostic());
    }

    [Test]
    public void should_remove_the_folder_with_an_empty_path()
    {
        _platforms[1].Path = @"D:\Jeux\ps2".AsOsAgnostic();

        _controller.ValidateShared(GivenPath("")).Errors.Should().BeEmpty();
        _controller.Update(GivenPath(""));

        _platforms[1].Path.Should().BeNull();
    }

    [TestCase("ps2")]
    [TestCase(" ")]
    [TestCase(@"D:\Jeux\..\ps2")]
    public void should_reject_a_path_that_is_not_valid(string path)
    {
        AssertInvalidPath(path.AsOsAgnostic(), "Invalid Path");
    }

    [TestCase(@"D:\Jeux\pc")]
    [TestCase(@"D:\Jeux\pc\ps2")]
    [TestCase(@"D:\Jeux")]
    [TestCase(@"D:\")]
    public void should_reject_a_path_that_overlaps_the_folder_of_another_platform(string path)
    {
        _platforms[0].Path = @"D:\Jeux\pc".AsOsAgnostic();

        AssertInvalidPath(path.AsOsAgnostic(), "the folder of pc");
    }

    [TestCase(@"D:\Corbeille")]
    [TestCase(@"D:\Corbeille\ps2")]
    public void should_reject_a_path_that_overlaps_the_recycling_bin(string path)
    {
        AssertInvalidPath(path.AsOsAgnostic(), "the recycling bin");
    }

    [Test]
    public void should_reject_a_path_that_holds_the_recycling_bin()
    {
        Mocker.GetMock<IConfigService>().SetupGet(s => s.RecycleBin).Returns(@"D:\Jeux\ps2\Corbeille".AsOsAgnostic());

        AssertInvalidPath(@"D:\Jeux\ps2".AsOsAgnostic(), "a parent of the recycling bin");
    }

    [TestCase(@"D:\GameARR\bin", "the folder of the application")]
    [TestCase(@"D:\GameARR\bin\ps2", "the folder of the application")]
    [TestCase(@"D:\GameARR\data\ps2", "the data folder of the application")]
    public void should_reject_a_path_that_overlaps_a_folder_of_the_application(string path, string name)
    {
        Mocker.GetMock<IAppFolderInfo>().SetupGet(s => s.StartUpFolder).Returns(@"D:\GameARR\bin".AsOsAgnostic());
        Mocker.GetMock<IAppFolderInfo>().SetupGet(s => s.AppDataFolder).Returns(@"D:\GameARR\data".AsOsAgnostic());

        AssertInvalidPath(path.AsOsAgnostic(), name);
    }

    [TestCase(false)]
    [TestCase(true)]
    public void should_reject_a_path_that_is_in_a_system_folder(bool isInside)
    {
        var systemFolder = SystemFolders.GetSystemFolders()[0];

        AssertInvalidPath(isInside ? Path.Combine(systemFolder, "ps2") : systemFolder, "a system folder");
    }

    [Test]
    public void should_reject_a_mapped_network_drive_for_a_windows_service()
    {
        WindowsOnly();

        var mount = new Mock<IMount>();
        mount.SetupGet(s => s.DriveType).Returns(DriveType.Network);
        Mocker.GetMock<IRuntimeInfo>().SetupGet(s => s.IsWindowsService).Returns(true);
        Mocker.GetMock<IDiskProvider>().Setup(s => s.GetMount(@"Z:\ps2")).Returns(mount.Object);

        AssertInvalidPath(@"Z:\ps2", "Mapped Network Drive");
    }

    [Test]
    public void should_reject_a_folder_that_does_not_exist()
    {
        Mocker.GetMock<IDiskProvider>().Setup(s => s.FolderExists(It.IsAny<string>())).Returns(false);

        AssertInvalidPath(@"D:\Jeux\ps2".AsOsAgnostic(), "does not exist");
    }

    [Test]
    public void should_reject_a_folder_that_is_not_writable()
    {
        Mocker.GetMock<IDiskProvider>().Setup(s => s.FolderWritable(It.IsAny<string>())).Returns(false);

        AssertInvalidPath(@"D:\Jeux\ps2".AsOsAgnostic(), "is not writable");
    }

    [Test]
    public void should_save_the_profile_of_a_platform_whose_disk_is_not_plugged_in()
    {
        _platforms[1].Path = @"D:\Jeux\ps2".AsOsAgnostic();
        Mocker.GetMock<IDiskProvider>().Setup(s => s.FolderExists(It.IsAny<string>())).Returns(false);

        _controller.ValidateShared(_platforms[1].ToResource()).Errors.Should().BeEmpty();
    }

    // Hades.iso and the folder Ico are linked to games, only Hades.iso is in D:\Autre
    private void GivenLinkedElements()
    {
        _platforms[1].Path = @"D:\Jeux\ps2".AsOsAgnostic();

        Mocker.GetMock<IMediaFileRepository>().Setup(s => s.GetFilesByPlatform(2)).Returns([
            new() { Id = 1, GameId = 1, PlatformId = 2, RelativePath = "Ico", IsFolder = true },
            new() { Id = 2, GameId = 2, PlatformId = 2, RelativePath = "Hades.iso" }
        ]);

        Mocker.GetMock<IDiskProvider>().Setup(s => s.FileExists(@"D:\Autre\Hades.iso".AsOsAgnostic())).Returns(true);
        Mocker.GetMock<IDiskProvider>().Setup(s => s.FolderExists(@"D:\Autre\Hades.iso".AsOsAgnostic())).Returns(false);
        Mocker.GetMock<IDiskProvider>().Setup(s => s.FolderExists(@"D:\Autre\Ico".AsOsAgnostic())).Returns(false);
        Mocker.GetMock<IDiskProvider>().Setup(s => s.GetFiles(@"D:\Autre\Ico".AsOsAgnostic(), true)).Returns(["ico.iso"]);
    }

    [Test]
    public void should_reject_another_folder_that_misses_a_game_and_name_the_game()
    {
        GivenLinkedElements();

        var error = _controller.ValidateShared(GivenPath(@"D:\Autre".AsOsAgnostic())).Errors.Should().ContainSingle().Subject;

        error.PropertyName.Should().Be("Path");
        error.ErrorMessage.Should().Contain("'Ico'").And.NotContain("Hades");
    }

    [Test]
    public void should_accept_another_folder_that_holds_every_game()
    {
        GivenLinkedElements();
        Mocker.GetMock<IDiskProvider>().Setup(s => s.FolderExists(@"D:\Autre\Ico".AsOsAgnostic())).Returns(true);

        _controller.ValidateShared(GivenPath(@"D:\Autre".AsOsAgnostic())).Errors.Should().BeEmpty();
    }

    [Test]
    public void should_not_remove_a_folder_that_holds_games()
    {
        GivenLinkedElements();

        var error = _controller.ValidateShared(GivenPath("")).Errors.Should().ContainSingle().Subject;

        error.PropertyName.Should().Be("Path");
        error.ErrorMessage.Should().Contain("'Hades.iso', 'Ico'");
    }

    [Test]
    public void should_store_a_value_left_out_as_not_allowed()
    {
        var resource = _platforms[1].ToResource();
        var format = resource.PreferenceProfile.Formats[0].Format;
        resource.PreferenceProfile.Formats.RemoveAt(0);

        _controller.Update(resource);

        _platforms[1].PreferenceProfile.Formats.Should().ContainSingle(i => i.Value == format).Which.Allowed.Should().BeFalse();
    }
}
