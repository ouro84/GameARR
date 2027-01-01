using NzbDrone.Common.Exceptions;

namespace NzbDrone.Core.MediaFiles.LibraryImport
{
    public class LibraryImportException : NzbDroneException
    {
        public LibraryImportException(string message)
            : base(message)
        {
        }
    }
}
