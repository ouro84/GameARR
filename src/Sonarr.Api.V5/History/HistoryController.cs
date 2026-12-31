using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.Download;
using NzbDrone.Core.History;
using NzbDrone.Core.Platforms;
using NzbDrone.Core.Tv;
using Sonarr.Api.V5.Contents;
using Sonarr.Api.V5.Games;
using Sonarr.Http;
using Sonarr.Http.Extensions;

namespace Sonarr.Api.V5.History;

[V5ApiController]
public class HistoryController : Controller
{
    private readonly IHistoryService _historyService;
    private readonly ICustomFormatCalculationService _formatCalculator;
    private readonly IUpgradableSpecification _upgradableSpecification;
    private readonly IFailedDownloadService _failedDownloadService;
    private readonly IGameService _gameService;
    private readonly IContentService _contentService;
    private readonly IPlatformService _platformService;

    public HistoryController(IHistoryService historyService,
                         ICustomFormatCalculationService formatCalculator,
                         IUpgradableSpecification upgradableSpecification,
                         IFailedDownloadService failedDownloadService,
                         IGameService gameService,
                         IContentService contentService,
                         IPlatformService platformService)
    {
        _historyService = historyService;
        _formatCalculator = formatCalculator;
        _upgradableSpecification = upgradableSpecification;
        _failedDownloadService = failedDownloadService;
        _gameService = gameService;
        _contentService = contentService;
        _platformService = platformService;
    }

    protected HistoryResource MapToResource(ContentHistory model, bool includeGame, bool includeContent)
    {
        var profile = _platformService.GetById(model.Content.PlatformId).PreferenceProfile;
        var resource = model.ToResource(profile, _formatCalculator);

        if (includeGame)
        {
            resource.Game = model.Game.ToResource();
        }

        if (includeContent)
        {
            resource.Content = model.Content.ToResource();
        }

        resource.QualityCutoffNotMet = _upgradableSpecification.CutoffNotMet(profile, model.Criteria);

        return resource;
    }

    [HttpGet]
    [Produces("application/json")]
    public Ok<PagingResource<HistoryResource>> GetHistory([FromQuery] PagingRequestResource paging, [FromQuery(Name = "eventType")] int[]? eventTypes, int? contentId, string? downloadId, [FromQuery] int[]? gameIds = null, [FromQuery] int[]? languages = null, [FromQuery] int[]? quality = null, [FromQuery] HistorySubresource[]? includeSubresources = null)
    {
        var pagingResource = new PagingResource<HistoryResource>(paging);
        var pagingSpec = pagingResource.MapToPagingSpec<HistoryResource, ContentHistory>(
            new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "date",
                "games.sortTitle",
                "quality"
            },
            "date",
            SortDirection.Descending);

        if (eventTypes != null && eventTypes.Any())
        {
            pagingSpec.FilterExpressions.Add(v => eventTypes.Contains((int)v.EventType));
        }

        if (contentId.HasValue)
        {
            pagingSpec.FilterExpressions.Add(h => h.ContentId == contentId);
        }

        if (downloadId.IsNotNullOrWhiteSpace())
        {
            pagingSpec.FilterExpressions.Add(h => h.DownloadId == downloadId);
        }

        if (gameIds != null && gameIds.Any())
        {
            pagingSpec.FilterExpressions.Add(h => gameIds.Contains(h.GameId));
        }

        var includeGame = includeSubresources.Contains(HistorySubresource.Game);
        var includeContent = includeSubresources.Contains(HistorySubresource.Content);

        return TypedResults.Ok(pagingSpec.ApplyToPage(h => _historyService.Paged(pagingSpec, languages, quality), h => MapToResource(h, includeGame, includeContent)));
    }

    [HttpGet("since")]
    [Produces("application/json")]
    public Ok<List<HistoryResource>> GetHistorySince(DateTime date, ContentHistoryEventType? eventType = null, [FromQuery] HistorySubresource[]? includeSubresources = null)
    {
        var includeGame = includeSubresources.Contains(HistorySubresource.Game);
        var includeContent = includeSubresources.Contains(HistorySubresource.Content);

        return TypedResults.Ok(_historyService.Since(date, eventType).Select(h => MapToResource(h, includeGame, includeContent)).ToList());
    }

    [HttpGet("game")]
    [Produces("application/json")]
    public Ok<List<HistoryResource>> GetGameHistory(int gameId, ContentHistoryEventType? eventType = null, [FromQuery] HistorySubresource[]? includeSubresources = null)
    {
        var game = _gameService.GetGame(gameId);
        var includeGame = includeSubresources.Contains(HistorySubresource.Game);
        var includeContent = includeSubresources.Contains(HistorySubresource.Content);

        return TypedResults.Ok(_historyService.GetByGame(gameId, eventType).Select(h =>
        {
            h.Game = game;

            return MapToResource(h, includeGame, includeContent);
        }).ToList());
    }

    [HttpGet("port")]
    [Produces("application/json")]
    public Ok<List<HistoryResource>> GetPortHistory(int gameId, int platformId, ContentHistoryEventType? eventType = null, [FromQuery] HistorySubresource[]? includeSubresources = null)
    {
        var game = _gameService.GetGame(gameId);
        var includeGame = includeSubresources.Contains(HistorySubresource.Game);
        var includeContent = includeSubresources.Contains(HistorySubresource.Content);

        return TypedResults.Ok(_historyService.GetByPort(gameId, platformId, eventType).Select(h =>
        {
            h.Game = game;

            return MapToResource(h, includeGame, includeContent);
        }).ToList());
    }

    [HttpGet("content")]
    [Produces("application/json")]
    public Ok<List<HistoryResource>> GetContentHistory(int contentId, ContentHistoryEventType? eventType = null, [FromQuery] HistorySubresource[]? includeSubresources = null)
    {
        var content = _contentService.GetContent(contentId);
        var game = _gameService.GetGame(content.GameId);
        var includeGame = includeSubresources.Contains(HistorySubresource.Game);
        var includeContent = includeSubresources.Contains(HistorySubresource.Content);

        return TypedResults.Ok(_historyService.GetByContent(contentId, eventType)
            .Select(h =>
            {
                h.Game = game;
                h.Content = content;

                return MapToResource(h, includeGame, includeContent);
            }).ToList());
    }

    [HttpPost("failed/{id:int}")]
    public NoContent MarkAsFailed([FromRoute] int id)
    {
        _failedDownloadService.MarkAsFailed(id);
        return TypedResults.NoContent();
    }
}
