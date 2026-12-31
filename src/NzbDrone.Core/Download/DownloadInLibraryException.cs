using NzbDrone.Common.Exceptions;

namespace NzbDrone.Core.Download
{
    public class DownloadInLibraryException : NzbDroneException
    {
        public DownloadInLibraryException(string message, params object[] args)
            : base(message, args)
        {
        }
    }
}
