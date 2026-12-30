namespace NzbDrone.Core.MetadataSource.Igdb;

// IGDB game types, measured on 2026-12-30 (issue #3). Every other type is left out: bundle (3), mod (5),
// episodic types (6, 7), fork (12), update (14) and those IGDB may add.
public static class IgdbGameTypes
{
    // Main Game, Standalone Expansion, Remake, Remaster
    public static readonly int[] Games = [0, 4, 8, 9];

    // Expanded Game, Port
    public static readonly int[] Ports = [10, 11];

    // DLC, Expansion, Pack / Addon
    public static readonly int[] Contents = [1, 2, 13];
}
