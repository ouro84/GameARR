namespace NzbDrone.Core.MediaFiles
{
    // A game that left its place and can still be put back: from the recycling bin, or from the
    // folder where it was set aside when there is no recycling bin
    public record RemovedElement(string OriginalPath, string RecycleBinPath, string AsidePath);
}
