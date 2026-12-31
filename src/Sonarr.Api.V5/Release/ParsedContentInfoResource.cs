using NzbDrone.Core.Parser.Model;

namespace Sonarr.Api.V5.Release;

public class ParsedContentInfoResource
{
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
            Criteria = parsedContentInfo.Criteria,
            ReleaseGroup = parsedContentInfo.ReleaseGroup,
            GameTitle = parsedContentInfo.GameTitle,
        };
    }
}
