using System;

namespace NzbDrone.Core.MediaFiles.LibraryImport
{
    // The Game that the user chose for an element, then what became of it
    public class LibraryImportElement : IEquatable<LibraryImportElement>
    {
        public int PlatformId { get; set; }
        public string Name { get; set; }
        public int IgdbId { get; set; }
        public LibraryImportResult Result { get; set; }
        public string Reason { get; set; }

        // Without the result, or the same command sent twice would run twice
        public bool Equals(LibraryImportElement other)
        {
            return other != null && PlatformId == other.PlatformId && Name == other.Name && IgdbId == other.IgdbId;
        }

        public override bool Equals(object obj)
        {
            return Equals(obj as LibraryImportElement);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(PlatformId, Name, IgdbId);
        }
    }

    public enum LibraryImportResult
    {
        Pending,
        Imported,
        Failed
    }
}
