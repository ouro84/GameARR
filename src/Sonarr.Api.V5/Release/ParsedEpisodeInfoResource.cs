using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;

namespace Sonarr.Api.V5.Release;

public class ParsedEpisodeInfoResource
{
    public QualityModel? Quality { get; set; }
    public string? ReleaseGroup { get; set; }
    public string? ReleaseHash { get; set; }
    public bool FullSeason { get; set; }
    public List<int> PlatformIds { get; set; } = [];
    public string? GameTitle { get; set; }
    public int[] ContentNumbers { get; set; } = [];
}

public static class ParsedEpisodeInfoResourceMapper
{
    public static ParsedEpisodeInfoResource ToResource(this ParsedEpisodeInfo parsedEpisodeInfo)
    {
        return new ParsedEpisodeInfoResource
        {
            Quality = parsedEpisodeInfo.Quality,
            ReleaseGroup = parsedEpisodeInfo.ReleaseGroup,
            ReleaseHash = parsedEpisodeInfo.ReleaseHash,
            FullSeason = parsedEpisodeInfo.FullSeason,
            PlatformIds = parsedEpisodeInfo.SeasonNumbers,
            GameTitle = parsedEpisodeInfo.SeriesTitle,
            ContentNumbers = parsedEpisodeInfo.EpisodeNumbers,
        };
    }
}
