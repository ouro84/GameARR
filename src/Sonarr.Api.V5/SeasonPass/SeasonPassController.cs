using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using NzbDrone.Core.Tv;
using Sonarr.Http;

namespace Sonarr.Api.V5.SeasonPass;

[V5ApiController]
public class SeasonPassController : Controller
{
    private readonly IGameService _gameService;
    private readonly IContentMonitoredService _episodeMonitoredService;

    public SeasonPassController(IGameService gameService, IContentMonitoredService episodeMonitoredService)
    {
        _gameService = gameService;
        _episodeMonitoredService = episodeMonitoredService;
    }

    [HttpPost]
    [Consumes("application/json")]
    public NoContent UpdateAll([FromBody] SeasonPassResource resource)
    {
        var gamesToUpdate = _gameService.GetGames(resource.Games.Select(s => s.Id));

        foreach (var s in resource.Games)
        {
            var game = gamesToUpdate.Single(c => c.Id == s.Id);

            if (s.Monitored.HasValue)
            {
                game.Monitored = s.Monitored.Value;
            }

            if (s.Seasons.Any())
            {
                foreach (var gamePort in game.Ports)
                {
                    var season = s.Seasons.FirstOrDefault(c => c.SeasonNumber == gamePort.PlatformId);

                    if (season != null)
                    {
                        gamePort.Monitored = season.Monitored;
                    }
                }
            }

            if (resource.MonitoringOptions != null && resource.MonitoringOptions.Monitor == MonitorTypes.None)
            {
                game.Monitored = false;
            }

            _episodeMonitoredService.SetContentMonitoredStatus(game, resource.MonitoringOptions.ToModel());
        }

        return TypedResults.NoContent();
    }
}
