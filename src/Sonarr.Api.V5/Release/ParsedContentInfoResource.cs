using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;

namespace Sonarr.Api.V5.Release;

public class ParsedContentInfoResource
{
    public QualityModel? Quality { get; set; }
    public ReleaseCriteria? Criteria { get; set; }
    public string? ReleaseGroup { get; set; }
    public string? GameTitle { get; set; }
}

public static class ParsedContentInfoResourceMapper
{
    public static ParsedContentInfoResource ToResource(this ParsedContentInfo parsedContentInfo)
    {
        return new ParsedContentInfoResource
        {
            Quality = parsedContentInfo.Quality,
            Criteria = parsedContentInfo.Criteria,
            ReleaseGroup = parsedContentInfo.ReleaseGroup,
            GameTitle = parsedContentInfo.GameTitle,
        };
    }
}
