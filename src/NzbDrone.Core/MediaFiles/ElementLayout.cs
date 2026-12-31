using NzbDrone.Common.Disk;

namespace NzbDrone.Core.MediaFiles
{
    // Extension ends the name of the element, and is empty for most folders. A folder of several discs also needs a
    // playlist that has the name of the folder: PlaylistName is the one to rename, NewPlaylist the text of the one to write.
    public record ElementLayout(string Extension, string PlaylistName = null, string NewPlaylist = null)
    {
        // Nothing to change in a folder that has this name
        public bool IsReady(string name)
        {
            return NewPlaylist == null && (PlaylistName == null || PlaylistName.Equals(name, DiskProviderBase.PathStringComparison));
        }
    }
}
