using Sonarr.Http.REST;

namespace Sonarr.Api.V5.Contents;

public class RenameContentResource : RestResource
{
    public int GameId { get; set; }
    public int PlatformId { get; set; }
    public List<int> ContentNumbers { get; set; } = [];
    public int ContentFileId { get; set; }
    public string? ExistingPath { get; set; }
    public string? NewPath { get; set; }
}

public static class RenameContentResourceMapper
{
    public static RenameContentResource ToResource(this NzbDrone.Core.MediaFiles.RenameEpisodeFilePreview model)
    {
        return new RenameContentResource
        {
            Id = model.EpisodeFileId,
            GameId = model.SeriesId,
            PlatformId = model.SeasonNumber,
            ContentNumbers = model.EpisodeNumbers.ToList(),
            ContentFileId = model.EpisodeFileId,
            ExistingPath = model.ExistingPath,
            NewPath = model.NewPath
        };
    }

    public static List<RenameContentResource> ToResource(this IEnumerable<NzbDrone.Core.MediaFiles.RenameEpisodeFilePreview> models)
    {
        return models.Select(ToResource).ToList();
    }
}
