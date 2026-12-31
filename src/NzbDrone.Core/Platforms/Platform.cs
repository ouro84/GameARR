using System.Collections.Generic;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Profiles.Preferences;

namespace NzbDrone.Core.Platforms;

// Id is what PlatformId designates (ADR 0005). Key, Name and IgdbIds come from PlatformCatalog,
// PreferenceProfile belongs to the user.
public class Platform : ModelBase
{
    public string Key { get; set; }
    public string Name { get; set; }
    public List<int> IgdbIds { get; set; }
    public PreferenceProfile PreferenceProfile { get; set; } = new();
}
