using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.Platforms;
using NzbDrone.Core.Tv;
using NzbDrone.SignalR;
using Sonarr.Api.V5.Contents;
using Sonarr.Http;
using Sonarr.Http.Extensions;

namespace Sonarr.Api.V5.Wanted;

[V5ApiController("wanted/cutoff")]
public class CutoffController : ContentControllerWithSignalR
{
    private readonly IContentCutoffService _contentCutoffService;

    public CutoffController(IContentCutoffService contentCutoffService,
                        IContentService contentService,
                        IGameService gameService,
                        IUpgradableSpecification upgradableSpecification,
                        ICustomFormatCalculationService formatCalculator,
                        IPlatformService platformService,
                        IBroadcastSignalRMessage signalRBroadcaster)
        : base(contentService, gameService, upgradableSpecification, formatCalculator, platformService, signalRBroadcaster)
    {
        _contentCutoffService = contentCutoffService;
    }

    [HttpGet]
    [Produces("application/json")]
    public Ok<PagingResource<ContentResource>> GetCutoffUnmetContents(
        [FromQuery] PagingRequestResource paging,
        [FromQuery] bool monitored = true,
        [FromQuery] List<int>? gameIds = null,
        [FromQuery] List<int>? qualityProfileIds = null,
        [FromQuery] HashSet<int>? gameTags = null,
        [FromQuery] List<int>? quality = null,
        [FromQuery] CutoffSubresource[]? includeSubresources = null)
    {
        var pagingResource = new PagingResource<ContentResource>(paging);
        var pagingSpec = pagingResource.MapToPagingSpec<ContentResource, Content>(
            new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "contents.releaseDate",
                "contents.lastSearchTime",
                "games.sortTitle",
                "quality"
            },
            "contents.releaseDate",
            SortDirection.Ascending);

        if (monitored)
        {
            pagingSpec.FilterExpressions.Add(v => v.Monitored == true && v.Game.Monitored == true);
        }
        else
        {
            pagingSpec.FilterExpressions.Add(v => v.Monitored == false || v.Game.Monitored == false);
        }

        if (gameIds?.Any() == true)
        {
            pagingSpec.FilterExpressions.Add(e => gameIds.Contains(e.GameId));
        }

        if (qualityProfileIds?.Any() == true)
        {
            pagingSpec.FilterExpressions.Add(e => qualityProfileIds.Contains(e.Game.QualityProfileId));
        }

        var includeGame = includeSubresources.Contains(CutoffSubresource.Game);
        var includeContentFile = includeSubresources.Contains(CutoffSubresource.ContentFile);
        var includeImages = includeSubresources.Contains(CutoffSubresource.Images);

        var resource = pagingSpec.ApplyToPage(spec => _contentCutoffService.ContentsWhereCutoffUnmet(spec, gameTags, quality), v => MapToResource(v, includeGame, includeContentFile, includeImages));

        return TypedResults.Ok(resource);
    }
}
