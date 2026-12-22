using NzbDrone.Core.Languages;
using NzbDrone.Core.Tv;

namespace Sonarr.Api.V5.Games;

public class GameEditorResource
{
    public List<int> GameIds { get; set; } = [];
    public bool? Monitored { get; set; }
    public NewItemMonitorTypes? MonitorNewItems { get; set; }
    public int? QualityProfileId { get; set; }
    public Language? Language { get; set; }
    public bool? SeasonFolder { get; set; }
    public string? RootFolderPath { get; set; }
    public List<int> Tags { get; set; } = [];
    public ApplyTags ApplyTags { get; set; }
    public bool MoveFiles { get; set; }
    public bool DeleteFiles { get; set; }
    public bool AddImportListExclusion { get; set; }
}
