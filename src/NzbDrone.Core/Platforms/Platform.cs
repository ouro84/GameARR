using System.Collections.Generic;
using NzbDrone.Core.Datastore;

namespace NzbDrone.Core.Platforms;

// Id is what PlatformId designates (ADR 0005). Key, Name and IgdbIds come from PlatformCatalog.
public class Platform : ModelBase
{
    public string Key { get; set; }
    public string Name { get; set; }
    public List<int> IgdbIds { get; set; }
}
