using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.Tv;
using NzbDrone.SignalR;
using Sonarr.Http;
using Sonarr.Http.REST;
using Sonarr.Http.REST.Attributes;

namespace Sonarr.Api.V5.Episodes;

[V5ApiController]
public class EpisodeController : EpisodeControllerWithSignalR
{
    public EpisodeController(IGameService gameService,
                         IContentService episodeService,
                         IUpgradableSpecification upgradableSpecification,
                         ICustomFormatCalculationService formatCalculator,
                         IBroadcastSignalRMessage signalRBroadcaster)
        : base(episodeService, gameService, upgradableSpecification, formatCalculator, signalRBroadcaster)
    {
    }

    [HttpGet]
    [Produces("application/json")]
    public Results<Ok<List<EpisodeResource>>, BadRequest> GetEpisodes(int? gameId, int? seasonNumber, [FromQuery]List<int> episodeIds, int? episodeFileId, [FromQuery] EpisodeSubresource[]? includeSubresources = null)
    {
        var includeGame = includeSubresources.Contains(EpisodeSubresource.Game);
        var includeEpisodeFile = includeSubresources.Contains(EpisodeSubresource.EpisodeFile);
        var includeImages = includeSubresources.Contains(EpisodeSubresource.Images);

        if (gameId.HasValue)
        {
            if (seasonNumber.HasValue)
            {
                return TypedResults.Ok(MapToResource(_episodeService.GetContentsByPort(gameId.Value, seasonNumber.Value), includeGame, includeEpisodeFile, includeImages));
            }

            return TypedResults.Ok(MapToResource(_episodeService.GetContentByGame(gameId.Value), includeGame, includeEpisodeFile, includeImages));
        }
        else if (episodeIds.Any())
        {
            return TypedResults.Ok(MapToResource(_episodeService.GetContents(episodeIds), includeGame, includeEpisodeFile, includeImages));
        }
        else if (episodeFileId.HasValue)
        {
            return TypedResults.Ok(MapToResource(_episodeService.GetContentsByFileId(episodeFileId.Value), includeGame, includeEpisodeFile, includeImages));
        }

        throw new BadRequestException("gameId or episodeIds must be provided");
    }

    [RestPutById]
    [Consumes("application/json")]
    public Ok<EpisodeResource> SetEpisodeMonitored([FromRoute] int id, [FromBody] EpisodeResource resource)
    {
        _episodeService.SetContentMonitored(id, resource.Monitored);

        resource = MapToResource(_episodeService.GetContent(id), false, false, false);

        return TypedResults.Ok(resource);
    }

    [HttpPut("monitor")]
    [Consumes("application/json")]
    public Ok<List<EpisodeResource>> SetEpisodesMonitored([FromBody] EpisodesMonitoredResource resource, [FromQuery] EpisodeSubresource[]? includeSubresources = null)
    {
        var includeImages = includeSubresources.Contains(EpisodeSubresource.Images);

        if (resource.EpisodeIds.Count == 1)
        {
            _episodeService.SetContentMonitored(resource.EpisodeIds.First(), resource.Monitored);
        }
        else
        {
            _episodeService.SetMonitored(resource.EpisodeIds, resource.Monitored);
        }

        var resources = MapToResource(_episodeService.GetContents(resource.EpisodeIds), false, false, includeImages);

        return TypedResults.Ok(resources);
    }
}
