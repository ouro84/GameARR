using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.Tv;
using NzbDrone.SignalR;
using Sonarr.Api.V5.Episodes;
using Sonarr.Http;
using Sonarr.Http.Extensions;

namespace Sonarr.Api.V5.Wanted;

[V5ApiController("wanted/cutoff")]
public class CutoffController : EpisodeControllerWithSignalR
{
    private readonly IContentCutoffService _episodeCutoffService;

    public CutoffController(IContentCutoffService episodeCutoffService,
                        IContentService episodeService,
                        IGameService gameService,
                        IUpgradableSpecification upgradableSpecification,
                        ICustomFormatCalculationService formatCalculator,
                        IBroadcastSignalRMessage signalRBroadcaster)
        : base(episodeService, gameService, upgradableSpecification, formatCalculator, signalRBroadcaster)
    {
        _episodeCutoffService = episodeCutoffService;
    }

    [HttpGet]
    [Produces("application/json")]
    public Ok<PagingResource<EpisodeResource>> GetCutoffUnmetEpisodes(
        [FromQuery] PagingRequestResource paging,
        [FromQuery] bool monitored = true,
        [FromQuery] List<int>? gameIds = null,
        [FromQuery] List<int>? qualityProfileIds = null,
        [FromQuery] HashSet<int>? gameTags = null,
        [FromQuery] List<int>? quality = null,
        [FromQuery] CutoffSubresource[]? includeSubresources = null)
    {
        var pagingResource = new PagingResource<EpisodeResource>(paging);
        var pagingSpec = pagingResource.MapToPagingSpec<EpisodeResource, Content>(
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
        var includeEpisodeFile = includeSubresources.Contains(CutoffSubresource.EpisodeFile);
        var includeImages = includeSubresources.Contains(CutoffSubresource.Images);

        var resource = pagingSpec.ApplyToPage(spec => _episodeCutoffService.ContentsWhereCutoffUnmet(spec, gameTags, quality), v => MapToResource(v, includeGame, includeEpisodeFile, includeImages));

        return TypedResults.Ok(resource);
    }
}
