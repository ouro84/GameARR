using System;
using System.Collections.Generic;
using System.IO;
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

        // A folder that took the place of a linked file is not that game, nor the other way round
        public static bool ElementExists(this IDiskProvider diskProvider, string path, bool isFolder)
        {
            return diskProvider.FolderExists(path) == isFolder && diskProvider.ElementExists(path);
        }

        public static long GetElementSize(this IDiskProvider diskProvider, string path)
        {
            return diskProvider.FolderExists(path) ? diskProvider.GetFolderSize(path) : diskProvider.GetFileSize(path);
        }

        // A game may need its empty folders: a folder that holds a game is left as it is, even when an
        // interrupted import left that game in a temporary folder
        public static void RemoveEmptyFolders(this IDiskProvider diskProvider, string path, IReadOnlyCollection<string> gameFolders)
        {
            foreach (var folder in diskProvider.GetDirectories(path).ToList())
            {
                if (gameFolders.Any(gameFolder => gameFolder.PathEquals(folder)) || DiskElementTransferService.IsTemporaryFolder(Path.GetFileName(folder)))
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
