using System.Collections.Generic;
using NzbDrone.Core.Messaging.Commands;

namespace NzbDrone.Core.MediaFiles.LibraryImport
{
    public class LibraryImportCommand : Command
    {
        public List<LibraryImportElement> Elements { get; set; } = [];

        public override bool SendUpdatesToClient => true;
        public override bool RequiresDiskAccess => true;
        public override bool IsLongRunning => true;
    }
}
