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

        _controller = new TestNamingSettingsController(namingConfigService.Object, filenameSampleService.Object);
    }

    // The form shows a validation failure under the field whose name matches PropertyName
    [TestCase("{Content Title}")]
    [TestCase("{Platform}/{Game Title}")]
    [TestCase("{Platform}\\{Game Title}")]
    public void should_report_an_invalid_format_on_its_own_property(string format)
    {
        var resource = new NamingSettingsResource { StandardContentFormat = format };

        _controller.ValidateShared(resource).Errors.Select(e => e.PropertyName).Should().Equal(nameof(NamingSettingsResource.StandardContentFormat));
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
            StandardContentFormat = "{Game Title}"
        };

        config.ToResource().ToModel().Should().BeEquivalentTo(config);
    }

    [Test]
    public void should_give_the_examples_of_the_saved_formats()
    {
        var examples = _controller.GetExamples(new NamingSettingsResource()).Value;

        examples.ContentExamples.Should().Equal("content");
    }

    [Test]
    public void should_give_no_example_of_an_invalid_format()
    {
        var examples = _controller.GetExamples(new NamingSettingsResource { Id = 1, StandardContentFormat = "{Content Title}" }).Value;

        examples.ContentExamples.Should().BeEmpty();
    }
}
