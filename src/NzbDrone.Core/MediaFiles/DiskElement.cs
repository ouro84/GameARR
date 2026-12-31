using NzbDrone.Core.MediaFiles.ContentImport;

namespace NzbDrone.Core.MediaFiles
{
    // The file or the folder that holds one game (ADR 0007). Rejection says why there is no game to take.
    public record DiskElement(string Path, bool IsFolder, string Format = null, ImportRejection Rejection = null);
}
