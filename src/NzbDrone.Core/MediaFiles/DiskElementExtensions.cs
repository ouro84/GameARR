using System.Linq;
using NzbDrone.Common.Disk;

namespace NzbDrone.Core.MediaFiles
{
    public static class DiskElementExtensions
    {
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
    }
}
