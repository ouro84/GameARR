namespace NzbDrone.Integration.Test.Fakes
{
    // Titles come from real indexers. Sizes are made up.
    public record FakeRelease(string Title, long Size, params int[] Categories);
}
