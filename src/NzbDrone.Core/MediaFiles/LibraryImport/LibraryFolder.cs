using System.Collections.Generic;

namespace NzbDrone.Core.MediaFiles.LibraryImport
{
    public class LibraryFolder
    {
        public int PlatformId { get; set; }

        // Null when the folder can be used
        public string UnusableReason { get; set; }
        public List<LibraryElement> Elements { get; set; } = [];
    }
}
