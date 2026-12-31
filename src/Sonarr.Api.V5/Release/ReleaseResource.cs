using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Tv;
using Sonarr.Api.V5.CustomFormats;
using Sonarr.Http.REST;

namespace Sonarr.Api.V5.Release;

public class ReleaseResource : RestResource
{
    public ParsedContentInfoResource? ParsedInfo { get; set; }
    public ReleaseInfoResource? Release { get; set; }
    public ReleaseDecisionResource? Decision { get; set; }
    public ReleaseHistoryResource? History { get; set; }
    public int QualityWeight { get; set; }
    public List<Language> Languages { get; set; } = [];
    public int? MappedPlatformId { get; set; }
    public int[] MappedContentNumbers { get; set; } = [];
    public int? MappedGameId { get; set; }
    public IEnumerable<ReleaseContentResource> MappedContentInfo { get; set; } = [];
    public bool ContentRequested { get; set; }
    public bool DownloadAllowed { get; set; }
    public int ReleaseWeight { get; set; }
    public List<CustomFormatResource>? CustomFormats { get; set; }
    public int CustomFormatScore { get; set; }
}

public static class ReleaseResourceMapper
{
    public static ReleaseResource ToResource(this DownloadDecision model)
    {
        var releaseInfo = model.RemoteContent.Release;
        var parsedContentInfo = model.RemoteContent.ParsedContentInfo;
        var remoteContent = model.RemoteContent;

        return new ReleaseResource
        {
            ParsedInfo = parsedContentInfo.ToResource(),
            Release = releaseInfo.ToResource(),
            Decision = new ReleaseDecisionResource(model),

            Languages = remoteContent.Languages,
            MappedGameId = remoteContent.Game?.Id,
            MappedPlatformId = remoteContent.Contents.FirstOrDefault()?.PlatformId,
            MappedContentNumbers = remoteContent.Contents.Select(v => v.ContentNumber).ToArray(),
            MappedContentInfo = remoteContent.Contents.Select(v => new ReleaseContentResource(v)),
            ContentRequested = remoteContent.ContentRequested,
            DownloadAllowed = remoteContent.DownloadAllowed,
            CustomFormatScore = remoteContent.CustomFormatScore,
            CustomFormats = remoteContent.CustomFormats?.ToResource(false),
        };
    }

    public static ReleaseResource MapDecision(this DownloadDecision decision, int initialWeight)
    {
        var release = decision.ToResource();

        release.ReleaseWeight = initialWeight;

        if (release.ParsedInfo?.Quality == null)
        {
            release.QualityWeight = 0;
        }
        else
        {
            release.QualityWeight = Quality.DefaultQualityDefinitions.Single(q => q.Quality == release.ParsedInfo.Quality.Quality).Weight * 100;
            release.QualityWeight += release.ParsedInfo.Quality.Revision.Real * 10;
            release.QualityWeight += release.ParsedInfo.Quality.Revision.Version;
        }

        return release;
    }
}

public class ReleaseContentResource
{
    public int Id { get; set; }
    public int PlatformId { get; set; }
    public int ContentNumber { get; set; }
    public string? Title { get; set; }

    public ReleaseContentResource()
    {
    }

    public ReleaseContentResource(Content content)
    {
        Id = content.Id;
        PlatformId = content.PlatformId;
        ContentNumber = content.ContentNumber;
        Title = content.Title;
    }
}
