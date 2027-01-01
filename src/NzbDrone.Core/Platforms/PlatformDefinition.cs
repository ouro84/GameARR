using System;
using System.Collections.Generic;
using System.Linq;

namespace NzbDrone.Core.Platforms;

// Labels are upper case, without separators: "SWITCH 2" is written "SWITCH2".
// UnreadableFormats lists the formats that ES-DE does not show (measured on issue #7 on 2026-12-30).
// ReadsPlaylists: ES-DE lists .m3u for the platform, in resources/systems/windows/es_systems.xml and
// resources/systems/linux/es_systems.xml of es-de/emulationstation-de, branch master (read on 2026-12-31).
public record PlatformDefinition(
    string Key,
    string Name,
    string EsDeFolder,
    IReadOnlyList<string> Labels,
    IReadOnlyList<string> Formats,
    IReadOnlyList<int> IgdbIds,
    IReadOnlyList<string> UnreadableFormats = null,
    bool IsSupported = true,
    bool ReadsPlaylists = false)
{
    // PC, Mac and Linux: nothing tells the files of a game from the others
    public bool AcceptsAnyFormat => Formats.Count == 0;

    public bool IsUnreadableByEsDe(string format)
    {
        return UnreadableFormats?.Contains(format) == true;
    }

    // "BIN/CUE" is one format, named by either of its two files
    public string FindFormat(string name)
    {
        return Formats.FirstOrDefault(f => f.Split('/').Contains(name, StringComparer.OrdinalIgnoreCase));
    }
}
