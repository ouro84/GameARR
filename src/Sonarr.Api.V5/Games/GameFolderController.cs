using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Tv;
using Sonarr.Http;

namespace Sonarr.Api.V5.Games;

[V5ApiController("game")]
public class GameFolderController : Controller
{
    private readonly IGameService _gameService;
    private readonly IBuildFileNames _fileNameBuilder;

    public GameFolderController(IGameService gameService, IBuildFileNames fileNameBuilder)
    {
        _gameService = gameService;
        _fileNameBuilder = fileNameBuilder;
    }

    [HttpGet("{id:int}/folder")]
    [Produces("application/json")]
    public Ok<GameFolderResource> GetFolder([FromRoute] int id)
    {
        var game = _gameService.GetGame(id);

        return TypedResults.Ok(new GameFolderResource
        {
            Folder = _fileNameBuilder.GetSeriesFolder(game)
        });
    }
}
