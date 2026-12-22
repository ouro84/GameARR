using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using NzbDrone.Core.Tv;
using Sonarr.Http;

namespace Sonarr.Api.V5.Ports;

[V5ApiController("port/monitor")]
public class PortMonitorController : Controller
{
    private readonly IGameService _gameService;
    private readonly IContentMonitoredService _episodeMonitoredService;

    public PortMonitorController(IGameService gameService, IContentMonitoredService episodeMonitoredService)
    {
        _gameService = gameService;
        _episodeMonitoredService = episodeMonitoredService;
    }

    [HttpPost]
    [Consumes("application/json")]
    public NoContent UpdateAll([FromBody] PortMonitorResource resource)
    {
        var gamesToUpdate = _gameService.GetGames(resource.Games.Select(s => s.Id));

        foreach (var s in resource.Games)
        {
            var game = gamesToUpdate.Single(c => c.Id == s.Id);

            if (s.Monitored.HasValue)
            {
                game.Monitored = s.Monitored.Value;
            }

            if (s.Ports.Any())
            {
                foreach (var gamePort in game.Ports)
                {
                    var port = s.Ports.FirstOrDefault(c => c.PlatformId == gamePort.PlatformId);

                    if (port != null)
                    {
                        gamePort.Monitored = port.Monitored;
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
