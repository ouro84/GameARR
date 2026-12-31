using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Instrumentation;

namespace NzbDrone.Core.MediaFiles
{
    public static class DiskElementExtensions
    {
        private static readonly Logger Logger = NzbDroneLogger.GetLogger(typeof(DiskElementExtensions));

        // A folder without any file no longer holds a game
        public static bool ElementExists(this IDiskProvider diskProvider, string path)
        {
            return diskProvider.FileExists(path) || (diskProvider.FolderExists(path) && diskProvider.GetFiles(path, true).Any());
        }

        public static long GetElementSize(this IDiskProvider diskProvider, string path)
        {
            return diskProvider.FolderExists(path) ? diskProvider.GetFolderSize(path) : diskProvider.GetFileSize(path);
        }

        // A game may need its empty folders: a folder that holds a game is left as it is
        public static void RemoveEmptyFolders(this IDiskProvider diskProvider, string path, IReadOnlyCollection<string> gameFolders)
        {
            foreach (var folder in diskProvider.GetDirectories(path).ToList())
            {
                if (gameFolders.Any(gameFolder => gameFolder.PathEquals(folder)))
                {
                    continue;
                }

                diskProvider.RemoveEmptyFolders(folder, gameFolders);

                if (!diskProvider.FolderEmpty(folder))
                {
                    continue;
                }

                try
                {
                    diskProvider.DeleteFolder(folder, false);
                }
                catch (Exception ex)
                {
                    Logger.Warn(ex, "Failed to remove empty directory {0}", folder);
                }
            }
        }
    }
}
