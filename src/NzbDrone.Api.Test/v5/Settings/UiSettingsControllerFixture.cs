using FluentAssertions;
using FluentValidation.Results;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Languages;
using NzbDrone.Test.Common;
using Sonarr.Api.V5.Settings;

namespace NzbDrone.Api.Test.v5.Settings;

[TestFixture]
public class UiSettingsControllerFixture : TestBase
{
    private class TestUiSettingsController : UiSettingsController
    {
        public TestUiSettingsController()
            : base(Mock.Of<IConfigFileProvider>(), Mock.Of<IConfigService>())
        {
        }

        public ValidationResult ValidateShared(UiSettingsResource resource) => SharedValidator.Validate(resource);
    }

    private static ValidationResult ValidateUiLanguage(int uiLanguage)
    {
        var controller = new TestUiSettingsController();

        return controller.ValidateShared(new UiSettingsResource { UiLanguage = uiLanguage });
    }

    [Test]
    public void should_accept_english_ui_language()
    {
        ValidateUiLanguage(Language.English.Id).IsValid.Should().BeTrue();
    }

    [Test]
    public void should_accept_french_ui_language()
    {
        ValidateUiLanguage(Language.French.Id).IsValid.Should().BeTrue();
    }

    [Test]
    public void should_reject_other_ui_language()
    {
        ValidateUiLanguage(Language.German.Id).IsValid.Should().BeFalse();
    }

    [Test]
    public void should_reject_unknown_ui_language()
    {
        ValidateUiLanguage(Language.Unknown.Id).IsValid.Should().BeFalse();
    }

    [Test]
    public void should_reject_ui_language_not_in_language_list()
    {
        ValidateUiLanguage(-1).IsValid.Should().BeFalse();
    }
}
