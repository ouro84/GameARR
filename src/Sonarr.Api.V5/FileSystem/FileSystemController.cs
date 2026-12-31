using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using NzbDrone.Common.Disk;
using Sonarr.Http;

namespace Sonarr.Api.V5.FileSystem;

[V5ApiController]
public class FileSystemController : Controller
{
    private readonly IFileSystemLookupService _fileSystemLookupService;
    private readonly IDiskProvider _diskProvider;

    public FileSystemController(IFileSystemLookupService fileSystemLookupService,
                            IDiskProvider diskProvider)
    {
        _fileSystemLookupService = fileSystemLookupService;
        _diskProvider = diskProvider;
    }

    [HttpGet]
    [Produces("application/json")]
    public Ok<FileSystemResult> GetContents(string? path, bool includeFiles = false, bool allowFoldersWithoutTrailingSlashes = false)
    {
        return TypedResults.Ok(_fileSystemLookupService.LookupContents(path, includeFiles, allowFoldersWithoutTrailingSlashes));
    }

    [HttpGet("type")]
    [Produces("application/json")]
    public Ok<FileSystemTypeResource> GetEntityType(string path)
    {
        if (_diskProvider.FileExists(path))
        {
            return TypedResults.Ok(new FileSystemTypeResource { Type = FileSystemEntityType.File });
        }

        // Return folder even if it doesn't exist on disk to avoid leaking anything from the UI about the underlying system
        return TypedResults.Ok(new FileSystemTypeResource { Type = FileSystemEntityType.Folder });
    }
}
