using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using NzbDrone.Core.MediaFiles.LibraryImport;
using Sonarr.Http;

namespace Sonarr.Api.V5.LibraryImport;

// The import itself is the command LibraryImport
[V5ApiController]
public class LibraryImportController : Controller
{
    private readonly ILibraryImportService _libraryImportService;

    public LibraryImportController(ILibraryImportService libraryImportService)
    {
        _libraryImportService = libraryImportService;
    }

    // Reading the size of a folder takes seconds when it holds thousands of files
    [HttpGet]
    [Produces("application/json")]
    public Ok<LibraryFolderResource> GetFolder(int platformId, bool includeFolderSizes = false)
    {
        return TypedResults.Ok(_libraryImportService.GetFolder(platformId, includeFolderSizes).ToResource());
    }
}
