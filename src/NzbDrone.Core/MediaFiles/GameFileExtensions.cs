using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NzbDrone.Core.Platforms;

namespace NzbDrone.Core.MediaFiles
{
    // The extensions of games come from the formats of the platforms: PlatformCatalog is the only list
    public static class GameFileExtensions
    {
        // These formats are folders, they have no extension
        private static readonly string[] FolderFormats = ["JB", "GOD"];

        // These files only name the other files of a game
        private static readonly HashSet<string> IndexExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".cue",
            ".gdi",
            ".m3u"
        };

        public static readonly IReadOnlySet<string> All = PlatformCatalog.All
            .SelectMany(GetFormatExtensions)
            .Concat(IndexExtensions)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        // A release name may end with a platform ("Zelda.N64"), which is not an extension to remove
        public static readonly IReadOnlySet<string> RemovableFromTitle = All
            .Where(extension => PlatformCatalog.FindByLabel(extension) == null)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        public static bool IsIndex(string path)
        {
            return IndexExtensions.Contains(Path.GetExtension(path));
        }

        public static bool IsImage(string path, PlatformDefinition platform)
        {
            return !IsIndex(path) && GetFormatExtensions(platform).Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase);
        }

        public static string FindFormat(string path, PlatformDefinition platform)
        {
            return platform.FindFormat(Path.GetExtension(path).TrimStart('.'));
        }

        private static IEnumerable<string> GetFormatExtensions(PlatformDefinition platform)
        {
            return platform.Formats
                .Except(FolderFormats)
                .SelectMany(format => format.Split('/'))
                .Select(name => "." + name.ToLowerInvariant());
        }
    }
}
