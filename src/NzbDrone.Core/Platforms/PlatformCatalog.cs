using System.Collections.Generic;
using System.Linq;

namespace NzbDrone.Core.Platforms;

// Platforms and formats come from docs/prd/0001-v1.md. A label counts as measured when it
// was seen in the indexer titles recorded on issue #4 on 2026-12-29. The IGDB identifiers
// and the ES-DE folders were measured on 2026-12-30 (issue #7 for the folders, null when the
// name was not measured). The Platforms table is filled from this list and matched
// on Key: never change the Key of a Platform.
public static class PlatformCatalog
{
    public const string PcKey = "pc";
    public const string MacKey = "mac";
    public const string LinuxKey = "linux";
    public const string Ps3Key = "ps3";

    public static readonly IReadOnlyList<PlatformDefinition> All =
    [
        new(PcKey, "PC", "windows", ["WIN", "WINX64", "PC", "WINDOWS"], [], [6]), // "PC" and "WINDOWS" not measured

        // Measured inside the names on 2027-01-01 (GameReleaseParser reads them there), never as a leading label.
        // ES-DE has no system for them: "macintosh" is the one of the old Macintosh.
        new(MacKey, "Mac", null, ["MACOS", "MACOSX", "OSX", "MAC"], [], [14]),
        new(LinuxKey, "Linux", null, ["LINUX"], [], [3]),

        // Not measured
        new("nes", "NES", "nes", ["NES", "FAMICOM"], ["NES", "ZIP", "7Z"], [18, 99]),

        // Not measured
        new("snes", "SNES", "snes", ["SNES", "SFC", "SUPERFAMICOM"], ["SFC", "SMC", "ZIP", "7Z"], [19, 58]),

        // Only "N64" measured
        new("n64", "N64", "n64", ["N64", "NINTENDO64"], ["N64", "Z64", "V64", "ZIP", "7Z"], [4]),

        // "GC" and "GCN" not measured
        new("gamecube", "GameCube", "gc", ["NGC", "GAMECUBE", "GC", "GCN"], ["ISO", "RVZ", "CISO", "GCZ"], [21], ReadsPlaylists: true),
        new("wii", "Wii", "wii", ["WII"], ["WBFS", "ISO", "RVZ"], [5], ReadsPlaylists: true),
        new("wiiu", "Wii U", "wiiu", ["WIIU"], ["WUA", "WUX", "WUD", "RPX"], [41]),
        new("switch", "Switch", "switch", ["SWITCH", "NSW"], ["NSP", "XCI", "NSZ", "XCZ"], [130], ["NSZ", "XCZ"]),

        // Not measured
        new("gb", "Game Boy", "gb", ["GB", "GAMEBOY"], ["GB", "ZIP", "7Z"], [33]),

        // Not measured
        new("gbc", "Game Boy Color", "gbc", ["GBC", "GAMEBOYCOLOR"], ["GBC", "ZIP", "7Z"], [22]),

        // Not measured
        new("gba", "Game Boy Advance", "gba", ["GBA", "GAMEBOYADVANCE"], ["GBA", "ZIP", "7Z"], [24]),

        // "DS" and "NINTENDODS" not measured. 159 is the DSi, a revision of the DS.
        new("ds", "DS", "nds", ["NDS", "DS", "NINTENDODS"], ["NDS"], [20, 159]),

        // "N3DS" and "NINTENDO3DS" not measured. 137 is the New Nintendo 3DS, a revision of the 3DS.
        new("3ds", "3DS", "n3ds", ["3DS", "N3DS", "NINTENDO3DS"], ["3DS", "CIA", "CCI"], [37, 137], ["CIA"]),

        // "PSX" and "PSONE" not measured
        new("ps1", "PS1", "psx", ["PS1", "PSX", "PSONE"], ["BIN/CUE", "CHD", "PBP"], [7], ReadsPlaylists: true),
        new("ps2", "PS2", "ps2", ["PS2"], ["ISO", "CHD", "IMG", "CSO"], [8], ReadsPlaylists: true),
        new(Ps3Key, "PS3", "ps3", ["PS3"], ["ISO", "PKG", "JB"], [9], ["PKG"]),
        new("psp", "PSP", "psp", ["PSP"], ["ISO", "CSO", "CHD", "PBP"], [38]),

        // Not measured
        new("psvita", "PS Vita", "psvita", ["PSVITA", "PSV", "VITA"], ["VPK", "PKG"], [46], ["VPK", "PKG"]),

        // Not measured
        new("mastersystem", "Master System", "mastersystem", ["MASTERSYSTEM", "SMS"], ["SMS", "ZIP", "7Z"], [64], ReadsPlaylists: true),

        // Not measured
        new("megadrive", "Mega Drive", "megadrive", ["MEGADRIVE", "MD", "GENESIS"], ["MD", "GEN", "SMD", "ZIP", "7Z"], [29], ReadsPlaylists: true),

        // Not measured
        new("saturn", "Saturn", "saturn", ["SATURN", "SS"], ["CHD", "BIN/CUE", "GDI", "CDI"], [32], ReadsPlaylists: true),

        // Not measured
        new("dreamcast", "Dreamcast", "dreamcast", ["DREAMCAST", "DC"], ["CHD", "BIN/CUE", "GDI", "CDI"], [23], ReadsPlaylists: true),

        // Not measured
        new("xbox", "Xbox", "xbox", ["XBOX"], ["ISO", "XEX", "GOD"], [11], ["XEX", "GOD"]),

        // "X360" not measured
        new("xbox360", "Xbox 360", "xbox360", ["XBOX360", "X360"], ["ISO", "XEX", "GOD"], [12], ["GOD"]),

        // Recognised so that they never pass for another Platform. Their formats are the measured ones.
        new("switch2", "Switch 2", null, ["SWITCH2", "NSW2"], ["NUP"], [508], IsSupported: false),
        new("ps4", "PS4", null, ["PS4"], ["PKG", "FPKG"], [48], IsSupported: false),
        new("ps5", "PS5", null, ["PS5"], ["PKG", "FPKG"], [167], IsSupported: false)
    ];

    private static readonly Dictionary<string, PlatformDefinition> ByLabel = All
        .SelectMany(platform => platform.Labels.Select(label => (label, platform)))
        .ToDictionary(p => p.label, p => p.platform);

    public static PlatformDefinition GetByKey(string key)
    {
        return All.Single(p => p.Key == key);
    }

    public static PlatformDefinition FindByLabel(string label)
    {
        var normalizedLabel = string.Concat(label.Where(char.IsLetterOrDigit)).ToUpperInvariant();

        return ByLabel.GetValueOrDefault(normalizedLabel);
    }
}
