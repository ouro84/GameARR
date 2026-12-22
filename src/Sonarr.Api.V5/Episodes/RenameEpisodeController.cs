using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using NzbDrone.Core.MediaFiles;
using Sonarr.Http;
using Sonarr.Http.REST;

namespace Sonarr.Api.V5.Episodes;

[V5ApiController("rename")]
public class RenameEpisodeController : Controller
{
    private readonly IRenameEpisodeFileService _renameEpisodeFileService;

    public RenameEpisodeController(IRenameEpisodeFileService renameEpisodeFileService)
    {
        _renameEpisodeFileService = renameEpisodeFileService;
    }

    [HttpGet]
    [Produces("application/json")]
    public Ok<List<RenameEpisodeResource>> GetEpisodes(int gameId, int? seasonNumber)
    {
        if (seasonNumber.HasValue)
        {
            return TypedResults.Ok(_renameEpisodeFileService.GetRenamePreviews(gameId, seasonNumber.Value).ToResource());
        }

        return TypedResults.Ok(_renameEpisodeFileService.GetRenamePreviews(gameId).ToResource());
    }

    [HttpGet("bulk")]
    [Produces("application/json")]
    public Results<Ok<List<RenameEpisodeResource>>, BadRequest> GetEpisodes([FromQuery] List<int> gameIds)
    {
        if (gameIds is { Count: 0 })
        {
            throw new BadRequestException("gameIds must be provided");
        }

        if (gameIds.Any(gameId => gameId <= 0))
        {
            throw new BadRequestException("gameIds must be positive integers");
        }

        return TypedResults.Ok(_renameEpisodeFileService.GetRenamePreviews(gameIds).ToResource());
    }
}
