namespace NzbDrone.Core.MediaFiles.LibraryImport
{
    // What the folder of a Platform holds and that no Game has. The Game is a proposal, read in the name: the user confirms it.
    public class LibraryElement
    {
        public string Name { get; set; }
        public bool IsFolder { get; set; }

        // Null for a folder, unless it was asked for
        public long? Size { get; set; }
        public string Title { get; set; }
        public int? Year { get; set; }

        // Null when the library has no such Game
        public int? GameId { get; set; }

        // On this Platform
        public bool HasFile { get; set; }
    }
}
