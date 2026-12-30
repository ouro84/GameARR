using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using FluentValidation.Results;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Organizer;
using NzbDrone.Test.Common;
using Sonarr.Api.V5.Settings;

namespace NzbDrone.Api.Test.v5.Settings;

[TestFixture]
public class NamingSettingsControllerFixture : TestBase
{
    private class TestNamingSettingsController : NamingSettingsController
    {
        public TestNamingSettingsController(INamingConfigService namingConfigService, IFilenameSampleService filenameSampleService)
            : base(namingConfigService, filenameSampleService)
        {
        }

        public ValidationResult ValidateShared(NamingSettingsResource resource) => SharedValidator.Validate(resource);
    }

    private TestNamingSettingsController _controller;

    [SetUp]
    public void Setup()
    {
        var namingConfigService = new Mock<INamingConfigService>();
        namingConfigService.Setup(s => s.GetConfig()).Returns(NamingConfig.Default);

        var filenameSampleService = new Mock<IFilenameSampleService>();
        filenameSampleService.Setup(s => s.GetContentSamples(It.IsAny<NamingConfig>())).Returns(new List<string> { "content" });
        filenameSampleService.Setup(s => s.GetGameFolderSamples(It.IsAny<NamingConfig>())).Returns(new List<string> { "game" });
        filenameSampleService.Setup(s => s.GetPortFolderSample(It.IsAny<NamingConfig>())).Returns("port");

        _controller = new TestNamingSettingsController(namingConfigService.Object, filenameSampleService.Object);
    }

    // The form shows a validation failure under the field whose name matches PropertyName
    [Test]
    public void should_report_each_invalid_format_on_its_own_property()
    {
        var resource = new NamingSettingsResource
        {
            StandardContentFormat = "{Content Title}",
            GameFolderFormat = "{Game Year}",
            PortFolderFormat = "{Game Title}"
        };

        _controller.ValidateShared(resource).Errors.Select(e => e.PropertyName).Should().Equal(
            nameof(NamingSettingsResource.StandardContentFormat),
            nameof(NamingSettingsResource.GameFolderFormat),
            nameof(NamingSettingsResource.PortFolderFormat));
    }

    [Test]
    public void should_carry_every_setting_both_ways()
    {
        var config = new NamingConfig
        {
            Id = 1,
            RenameContents = true,
            ReplaceIllegalCharacters = true,
            ColonReplacementFormat = ColonReplacementFormat.Custom,
            CustomColonReplacementFormat = "_",
            StandardContentFormat = "{Game Title}",
            GameFolderFormat = "{Game TitleYear}",
            PortFolderFormat = "{Platform}"
        };

        config.ToResource().ToModel().Should().BeEquivalentTo(config);
    }

    [Test]
    public void should_give_the_examples_of_the_saved_formats()
    {
        var examples = _controller.GetExamples(new NamingSettingsResource()).Value;

        examples.ContentExamples.Should().Equal("content");
        examples.GameFolderExamples.Should().Equal("game");
        examples.PortFolderExample.Should().Be("port");
    }

    [Test]
    public void should_give_no_example_of_an_invalid_format()
    {
        var examples = _controller.GetExamples(new NamingSettingsResource { Id = 1, StandardContentFormat = "{Content Title}" }).Value;

        examples.ContentExamples.Should().BeEmpty();
        examples.GameFolderExamples.Should().BeEmpty();
        examples.PortFolderExample.Should().BeNull();
    }
}
