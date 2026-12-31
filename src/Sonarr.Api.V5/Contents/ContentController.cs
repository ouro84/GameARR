using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.Platforms;
using NzbDrone.Core.Tv;
using NzbDrone.SignalR;
using Sonarr.Http;
using Sonarr.Http.REST;
using Sonarr.Http.REST.Attributes;

namespace Sonarr.Api.V5.Contents;

[V5ApiController]
public class ContentController : ContentControllerWithSignalR
{
    public ContentController(IGameService gameService,
                         IContentService contentService,
                         IUpgradableSpecification upgradableSpecification,
                         ICustomFormatCalculationService formatCalculator,
                         IPlatformService platformService,
                         IPlatformPathService platformPathService,
                         IBroadcastSignalRMessage signalRBroadcaster)
        : base(contentService, gameService, upgradableSpecification, formatCalculator, platformService, platformPathService, signalRBroadcaster)
    {
    }

    [HttpGet]
    [Produces("application/json")]
    public Results<Ok<List<ContentResource>>, BadRequest> GetContents(int? gameId, int? platformId, [FromQuery]List<int> contentIds, int? contentFileId, [FromQuery] ContentSubresource[]? includeSubresources = null)
    {
        var includeGame = includeSubresources.Contains(ContentSubresource.Game);
        var includeContentFile = includeSubresources.Contains(ContentSubresource.ContentFile);
        var includeImages = includeSubresources.Contains(ContentSubresource.Images);

        if (gameId.HasValue)
        {
            if (platformId.HasValue)
            {
                return TypedResults.Ok(MapToResource(_contentService.GetContentsByPort(gameId.Value, platformId.Value), includeGame, includeContentFile, includeImages));
            }

            return TypedResults.Ok(MapToResource(_contentService.GetContentByGame(gameId.Value), includeGame, includeContentFile, includeImages));
        }
        else if (contentIds.Any())
        {
            return TypedResults.Ok(MapToResource(_contentService.GetContents(contentIds), includeGame, includeContentFile, includeImages));
        }
        else if (contentFileId.HasValue)
        {
            return TypedResults.Ok(MapToResource(_contentService.GetContentsByFileId(contentFileId.Value), includeGame, includeContentFile, includeImages));
        }

        throw new BadRequestException("gameId or contentIds must be provided");
    }

    [RestPutById]
    [Consumes("application/json")]
    public Ok<ContentResource> SetContentMonitored([FromRoute] int id, [FromBody] ContentResource resource)
    {
        _contentService.SetContentMonitored(id, resource.Monitored);

        resource = MapToResource(_contentService.GetContent(id), false, false, false);

        return TypedResults.Ok(resource);
    }

    [HttpPut("monitor")]
    [Consumes("application/json")]
    public Ok<List<ContentResource>> SetContentsMonitored([FromBody] ContentsMonitoredResource resource, [FromQuery] ContentSubresource[]? includeSubresources = null)
    {
        var includeImages = includeSubresources.Contains(ContentSubresource.Images);

        if (resource.ContentIds.Count == 1)
        {
            _contentService.SetContentMonitored(resource.ContentIds.First(), resource.Monitored);
        }
        else
        {
            _contentService.SetMonitored(resource.ContentIds, resource.Monitored);
        }

        var resources = MapToResource(_contentService.GetContents(resource.ContentIds), false, false, includeImages);

        return TypedResults.Ok(resources);
    }
}
