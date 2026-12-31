using NzbDrone.Common.Exceptions;

namespace NzbDrone.Core.MediaFiles
{
    // Nothing was touched on disk: the message says why
    public class DeletionRefusedException : NzbDroneException
    {
        public DeletionRefusedException(string message)
            : base(message)
        {
        }
    }
}
