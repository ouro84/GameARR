using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NzbDrone.Common.EnvironmentInfo;
using NzbDrone.Common.Extensions;

namespace NzbDrone.Core.Platforms;

// The name of a file or a folder that is directly in the folder of a Platform
public static class ElementName
{
    // ES-DE shows a folder with one of these endings as one game
    public const string PlaylistSuffix = ".m3u";
    public const string Ps3Suffix = ".ps3";

    // macOS only takes a folder for an application with this ending
    public const string MacApplicationSuffix = ".app";

    private static readonly string[] FolderSuffixes = [PlaylistSuffix, Ps3Suffix, MacApplicationSuffix];

    // Path.Combine would accept an empty or absolute path, and give a folder that holds other games.
    // Windows drops the dots and the spaces at the end of a name: "..." and ". " name the folder itself.
    public static bool IsValid(string name)
    {
        return name.IsNotNullOrWhiteSpace() &&
               name.IndexOfAny(['\\', '/']) < 0 &&
               !Path.IsPathRooted(name) &&
               name.Trim('.', ' ').Length > 0;
    }

    // The same for two names of the same element
    public static string GetKey(string name)
    {
        var normalizedName = name.Normalize();

        return OsInfo.IsWindows ? normalizedName.TrimEnd('.', ' ').ToUpperInvariant() : normalizedName;
    }

    // What follows the last dot of a folder name is a part of the name
    public static string GetTitle(string name, bool isFolder)
    {
        return isFolder && GetFolderSuffix(name).Length == 0
            ? name
            : Path.GetFileNameWithoutExtension(name);
    }

    public static string GetFolderSuffix(string name)
    {
        var suffix = Path.GetExtension(name);

        return FolderSuffixes.Contains(suffix, StringComparer.OrdinalIgnoreCase) ? suffix : string.Empty;
    }

    // Two games that only differ by their extension, their case or their type have the same name
    public static bool AreAlike(string name, bool isFolder, string otherName, bool isOtherFolder)
    {
        return GetSimilarNames(name, isFolder).Intersect(GetSimilarNames(otherName, isOtherFolder), StringComparer.OrdinalIgnoreCase).Any();
    }

    private static IEnumerable<string> GetSimilarNames(string name, bool isFolder)
    {
        return new[] { name, GetTitle(name, isFolder) }.Select(n => n.Normalize().TrimEnd('.', ' '));
    }
}
