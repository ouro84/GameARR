using System.Collections.Generic;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Profiles.Preferences;

namespace NzbDrone.Core.Platforms;

// Id is what PlatformId designates (ADR 0005). Key, Name and IgdbIds come from PlatformCatalog,
// Path and PreferenceProfile belong to the user. Path is null until a folder is chosen.
public class Platform : ModelBase
{
    public string Key { get; set; }
    public string Name { get; set; }
    public List<int> IgdbIds { get; set; }
    public string Path { get; set; }
    public PreferenceProfile PreferenceProfile { get; set; } = new();
}
