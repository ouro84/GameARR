using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;

namespace Sonarr.Api.V5.Release;

public class ParsedContentInfoResource
{
    public QualityModel? Quality { get; set; }
    public string? ReleaseGroup { get; set; }
    public string? ReleaseHash { get; set; }
    public bool FullPort { get; set; }
    public List<int> PlatformIds { get; set; } = [];
    public string? GameTitle { get; set; }
    public int[] ContentNumbers { get; set; } = [];
}

public static class ParsedContentInfoResourceMapper
{
    public static ParsedContentInfoResource ToResource(this ParsedContentInfo parsedContentInfo)
    {
        return new ParsedContentInfoResource
        {
            Quality = parsedContentInfo.Quality,
            ReleaseGroup = parsedContentInfo.ReleaseGroup,
            ReleaseHash = parsedContentInfo.ReleaseHash,
            FullPort = parsedContentInfo.FullPort,
            PlatformIds = parsedContentInfo.PlatformIds,
            GameTitle = parsedContentInfo.GameTitle,
            ContentNumbers = parsedContentInfo.ContentNumbers,
        };
    }
}
