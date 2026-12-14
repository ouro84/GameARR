using FluentValidation;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Languages;
using Sonarr.Http;

namespace Sonarr.Api.V5.Settings;

[V5ApiController("settings/ui")]
public class UiSettingsController : SettingsController<UiSettingsResource>
{
    public UiSettingsController(IConfigFileProvider configFileProvider, IConfigService configService)
        : base(configFileProvider, configService)
    {
        // Only English and French translations ship (ADR 0004). The frontend
        // offers the same two languages: keep in sync with UI_LANGUAGE_NAMES in
        // frontend/src/Settings/UI/UISettings.tsx.
        SharedValidator.RuleFor(c => c.UiLanguage)
                       .Must(value => value == Language.English.Id || value == Language.French.Id)
                       .WithMessage("UI Language must be English or French");

        SharedValidator.RuleFor(c => c.HeaderColor)
                       .Must(value => value is "gradient" or "fullColor")
                       .WithMessage("Header Color must be 'gradient' or 'fullColor'")
                       .When(c => c.HeaderColor != null);
    }

    protected override UiSettingsResource ToResource(IConfigFileProvider configFile, IConfigService model)
    {
        return UiSettingsResourceMapper.ToResource(configFile, model);
    }
}
