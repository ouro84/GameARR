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
    public static RenameContentResource ToResource(this NzbDrone.Core.MediaFiles.RenameContentFilePreview model)
    {
        return new RenameContentResource
        {
            Id = model.ContentFileId,
            GameId = model.GameId,
            PlatformId = model.PlatformId,
            ContentNumbers = model.ContentNumbers.ToList(),
            ContentFileId = model.ContentFileId,
            ExistingPath = model.ExistingPath,
            NewPath = model.NewPath
        };
    }

    public static List<RenameContentResource> ToResource(this IEnumerable<NzbDrone.Core.MediaFiles.RenameContentFilePreview> models)
    {
        return models.Select(ToResource).ToList();
    }
}
