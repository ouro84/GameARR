using NzbDrone.Core.Organizer;

namespace Sonarr.Api.V5.Settings;

public class NamingExampleResource
{
    public string? SingleContentExample { get; set; }
    public string? MultiContentExample { get; set; }
    public string? GameFolderExample { get; set; }
    public string? PortFolderExample { get; set; }
}

public static class NamingConfigResourceMapper
{
    public static NamingSettingsResource ToResource(this NamingConfig model)
    {
        return new NamingSettingsResource
        {
            Id = model.Id,

            RenameContents = model.RenameEpisodes,
            ReplaceIllegalCharacters = model.ReplaceIllegalCharacters,
            ColonReplacementFormat = (int)model.ColonReplacementFormat,
            CustomColonReplacementFormat = model.CustomColonReplacementFormat,
            MultiContentStyle = (int)model.MultiEpisodeStyle,
            StandardContentFormat = model.StandardEpisodeFormat,
            GameFolderFormat = model.SeriesFolderFormat,
            PortFolderFormat = model.SeasonFolderFormat
        };
    }

    public static NamingConfig ToModel(this NamingSettingsResource resource)
    {
        return new NamingConfig
        {
            Id = resource.Id,

            RenameEpisodes = resource.RenameContents,
            ReplaceIllegalCharacters = resource.ReplaceIllegalCharacters,
            MultiEpisodeStyle = (MultiEpisodeStyle)resource.MultiContentStyle,
            ColonReplacementFormat = (ColonReplacementFormat)resource.ColonReplacementFormat,
            CustomColonReplacementFormat = resource.CustomColonReplacementFormat ?? "",
            StandardEpisodeFormat = resource.StandardContentFormat,
            SeriesFolderFormat = resource.GameFolderFormat,
            SeasonFolderFormat = resource.PortFolderFormat
        };
    }
}
