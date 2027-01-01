namespace NzbDrone.Core.MediaFiles
{
    public enum DeleteMediaFileReason
    {
        MissingFromDisk,
        Manual,
        Upgrade,
        NoLinkedContents,
        ManualOverride,

        // By the user: the element stays on disk
        Unlinked
    }
}
