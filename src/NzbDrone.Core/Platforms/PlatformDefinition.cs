using System.Collections.Generic;

namespace NzbDrone.Core.Platforms;

// Labels are upper case, without separators: "SWITCH 2" is written "SWITCH2".
public record PlatformDefinition(string Key, string Name, IReadOnlyList<string> Labels, IReadOnlyList<string> Formats, IReadOnlyList<int> IgdbIds, bool IsSupported = true);
