using NzbDrone.Core.MediaFiles.LibraryImport;

namespace Sonarr.Api.V5.LibraryImport;

public class LibraryFolderResource
{
    public int PlatformId { get; set; }

    // Null when the folder can be used
    public string? UnusableReason { get; set; }
    public List<LibraryElementResource> Elements { get; set; } = [];
}

public class LibraryElementResource
{
    public required string Name { get; set; }
    public bool IsFolder { get; set; }

    // Null for a folder, unless it was asked for
    public long? Size { get; set; }
    public required string Title { get; set; }
    public int? Year { get; set; }

    // The Game of the library that the name designates, if any, and whether it already has a file on this platform
    public int? GameId { get; set; }
    public bool HasFile { get; set; }
}

public static class LibraryFolderResourceMapper
{
    public static LibraryFolderResource ToResource(this LibraryFolder model)
    {
        return new LibraryFolderResource
        {
            PlatformId = model.PlatformId,
            UnusableReason = model.UnusableReason,
            Elements = model.Elements.ConvertAll(ToResource)
        };
    }

    private static LibraryElementResource ToResource(LibraryElement model)
    {
        return new LibraryElementResource
        {
            Name = model.Name,
            IsFolder = model.IsFolder,
            Size = model.Size,
            Title = model.Title,
            Year = model.Year,
            GameId = model.GameId,
            HasFile = model.HasFile
        };
    }
}
