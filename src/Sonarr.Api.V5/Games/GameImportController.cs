using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using NzbDrone.Core.Tv;
using Sonarr.Http;

namespace Sonarr.Api.V5.Games
{
    [V5ApiController("game/import")]
    public class GameImportController : Controller
    {
        private readonly IAddGameService _addGameService;

        public GameImportController(IAddGameService addGameService)
        {
            _addGameService = addGameService;
        }

        [HttpPost]
        [Consumes("application/json")]
        [Produces("application/json")]
        public Ok<List<GameResource>> Import([FromBody] List<GameResource> resource)
        {
            var newGames = resource.ToModel();

            return TypedResults.Ok(_addGameService.AddGames(newGames).ToResource());
        }
    }
}
