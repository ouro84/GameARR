using NzbDrone.Common.Exceptions;

namespace NzbDrone.Core.Platforms;

// The message tells the user why nothing was done in the folder of the Platform
public class PlatformFolderException : NzbDroneException
{
    public PlatformFolderException(string message)
        : base(message)
    {
    }
}
