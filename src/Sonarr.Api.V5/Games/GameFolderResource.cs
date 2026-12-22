using NzbDrone.Core.Languages;

namespace Sonarr.Api.V5.Games;

public class GameFolderResource
{
    public required Language Language { get; set; }
    public required string Folder { get; set; }
}
