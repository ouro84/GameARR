using System;
using System.IO;
using System.Linq;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Platforms;

public interface IPlatformPathService
{
    string GetPath(Game game, ContentFile file);
    bool TryGetPath(Game game, ContentFile file, out string path);
}

// The only place that gives the full path of what a Content has on disk
public class PlatformPathService : IPlatformPathService
{
    // Path.Combine would accept an empty or absolute path, and give a folder that holds other games
    public string GetPath(Game game, ContentFile file)
    {
        if (TryGetPath(game, file, out var path))
        {
            return path;
        }

        throw new InvalidOperationException(game.Path.IsNullOrWhiteSpace()
            ? $"The game '{game.Title}' has no folder"
            : $"'{file.RelativePath}' is not the path of a file or a folder inside '{game.Path}'");
    }

    public bool TryGetPath(Game game, ContentFile file, out string path)
    {
        path = game.Path.IsNotNullOrWhiteSpace() && IsInsideFolder(file.RelativePath) ? Path.Combine(game.Path, file.RelativePath) : null;

        return path != null;
    }

    // Windows drops the dots and the spaces at the end of a name: "..." and ". " name the folder itself
    private static bool IsInsideFolder(string relativePath)
    {
        return relativePath.IsNotNullOrWhiteSpace() &&
               !Path.IsPathRooted(relativePath) &&
               relativePath.Split('\\', '/').All(name => name.Trim('.', ' ').Length > 0);
    }
}
