using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using NzbDrone.Core.MediaFiles;
using Sonarr.Http;
using Sonarr.Http.REST;

namespace Sonarr.Api.V5.Contents;

[V5ApiController("rename")]
public class RenameContentController : Controller
{
    private readonly IRenameEpisodeFileService _renameContentFileService;

    public RenameContentController(IRenameEpisodeFileService renameContentFileService)
    {
        _renameContentFileService = renameContentFileService;
    }

    [HttpGet]
    [Produces("application/json")]
    public Ok<List<RenameContentResource>> GetContents(int gameId, int? platformId)
    {
        if (platformId.HasValue)
        {
            return TypedResults.Ok(_renameContentFileService.GetRenamePreviews(gameId, platformId.Value).ToResource());
        }

        return TypedResults.Ok(_renameContentFileService.GetRenamePreviews(gameId).ToResource());
    }

    [HttpGet("bulk")]
    [Produces("application/json")]
    public Results<Ok<List<RenameContentResource>>, BadRequest> GetContents([FromQuery] List<int> gameIds)
    {
        if (gameIds is { Count: 0 })
        {
            throw new BadRequestException("gameIds must be provided");
        }

        if (gameIds.Any(gameId => gameId <= 0))
        {
            throw new BadRequestException("gameIds must be positive integers");
        }

        return TypedResults.Ok(_renameContentFileService.GetRenamePreviews(gameIds).ToResource());
    }
}
