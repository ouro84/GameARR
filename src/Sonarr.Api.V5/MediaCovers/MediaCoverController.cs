using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.StaticFiles;
using NzbDrone.Common.Disk;
using NzbDrone.Common.EnvironmentInfo;
using NzbDrone.Common.Extensions;
using Sonarr.Http;

namespace Sonarr.Api.V5.MediaCovers;

[V5ApiController]
public class MediaCoverController : Controller
{
    private readonly IAppFolderInfo _appFolderInfo;
    private readonly IDiskProvider _diskProvider;
    private readonly IContentTypeProvider _mimeTypeProvider;

    public MediaCoverController(IAppFolderInfo appFolderInfo, IDiskProvider diskProvider)
    {
        _appFolderInfo = appFolderInfo;
        _diskProvider = diskProvider;
        _mimeTypeProvider = new FileExtensionContentTypeProvider();
    }

    [HttpGet(@"{gameId:int}/{filename:regex((.+)\.(jpg|png|gif))}")]
    [Produces("image/jpeg", "image/png", "image/gif")]
    public Results<PhysicalFileHttpResult, NotFound> GetMediaCover(int gameId, string filename)
    {
        var filePath = Path.Combine(_appFolderInfo.GetAppDataPath(), "MediaCover", gameId.ToString(), filename);

        if (!_diskProvider.FileExists(filePath) || _diskProvider.GetFileSize(filePath) == 0)
        {
            return TypedResults.NotFound();
        }

        return TypedResults.PhysicalFile(filePath, GetContentType(filePath));
    }

    private string GetContentType(string filePath)
    {
        if (!_mimeTypeProvider.TryGetContentType(filePath, out var contentType))
        {
            contentType = "application/octet-stream";
        }

        return contentType;
    }
}
