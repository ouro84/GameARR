using NzbDrone.Core.MediaCover;
using NzbDrone.Core.Tv;

namespace Sonarr.Api.V5.Games;

public class PortResource
{
    public int PlatformId { get; set; }
    public bool Monitored { get; set; }
    public string? Title { get; set; }
    public PortStatisticsResource? Statistics { get; set; }
    public List<MediaCover>? Images { get; set; }
}

public static class PortResourceMapper
{
    public static PortResource ToResource(this Port model, bool includeImages = false)
    {
        return new PortResource
        {
            PlatformId = model.PlatformId,
            Monitored = model.Monitored,
            Title = model.Title,
            Images = includeImages ? model.Images : null
        };
    }

    public static Port ToModel(this PortResource resource)
    {
        return new Port
        {
            PlatformId = resource.PlatformId,
            Monitored = resource.Monitored,
            Title = resource.Title
        };
    }

    public static List<PortResource> ToResource(this IEnumerable<Port> models, bool includeImages = false)
    {
        return models.Select(s => ToResource(s, includeImages)).ToList();
    }

    public static List<Port> ToModel(this IEnumerable<PortResource> resources)
    {
        return resources.Select(ToModel).ToList();
    }
}
