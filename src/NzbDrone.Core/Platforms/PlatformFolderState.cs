namespace NzbDrone.Core.Platforms;

public enum PlatformFolderState
{
    // The only state in which GameARR writes, deletes or concludes that an element is missing
    Usable,

    // The user did not choose a folder
    NotSet,
    Missing,

    // Empty although it should hold elements: the mount point of a disk that is not plugged in
    Unplugged
}
