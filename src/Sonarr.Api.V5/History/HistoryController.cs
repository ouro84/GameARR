using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.Download;
using NzbDrone.Core.History;
using NzbDrone.Core.Tv;
using Sonarr.Api.V5.Episodes;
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
    private readonly IContentService _episodeService;

    public HistoryController(IHistoryService historyService,
                         ICustomFormatCalculationService formatCalculator,
                         IUpgradableSpecification upgradableSpecification,
                         IFailedDownloadService failedDownloadService,
                         IGameService gameService,
                         IContentService episodeService)
    {
        _historyService = historyService;
        _formatCalculator = formatCalculator;
        _upgradableSpecification = upgradableSpecification;
        _failedDownloadService = failedDownloadService;
        _gameService = gameService;
        _episodeService = episodeService;
    }

    protected HistoryResource MapToResource(EpisodeHistory model, bool includeGame, bool includeEpisode)
    {
        var resource = model.ToResource(_formatCalculator);

        if (includeGame)
        {
            resource.Game = model.Series.ToResource();
        }

        if (includeEpisode)
        {
            resource.Episode = model.Episode.ToResource();
        }

        if (model.Series != null)
        {
            resource.QualityCutoffNotMet = _upgradableSpecification.QualityCutoffNotMet(model.Series.QualityProfile.Value, model.Quality);
        }

        return resource;
    }

    [HttpGet]
    [Produces("application/json")]
    public Ok<PagingResource<HistoryResource>> GetHistory([FromQuery] PagingRequestResource paging, [FromQuery(Name = "eventType")] int[]? eventTypes, int? episodeId, string? downloadId, [FromQuery] int[]? gameIds = null, [FromQuery] int[]? languages = null, [FromQuery] int[]? quality = null, [FromQuery] HistorySubresource[]? includeSubresources = null)
    {
        var pagingResource = new PagingResource<HistoryResource>(paging);
        var pagingSpec = pagingResource.MapToPagingSpec<HistoryResource, EpisodeHistory>(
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

        if (episodeId.HasValue)
        {
            pagingSpec.FilterExpressions.Add(h => h.EpisodeId == episodeId);
        }

        if (downloadId.IsNotNullOrWhiteSpace())
        {
            pagingSpec.FilterExpressions.Add(h => h.DownloadId == downloadId);
        }

        if (gameIds != null && gameIds.Any())
        {
            pagingSpec.FilterExpressions.Add(h => gameIds.Contains(h.SeriesId));
        }

        var includeGame = includeSubresources.Contains(HistorySubresource.Game);
        var includeEpisode = includeSubresources.Contains(HistorySubresource.Episode);

        return TypedResults.Ok(pagingSpec.ApplyToPage(h => _historyService.Paged(pagingSpec, languages, quality), h => MapToResource(h, includeGame, includeEpisode)));
    }

    [HttpGet("since")]
    [Produces("application/json")]
    public Ok<List<HistoryResource>> GetHistorySince(DateTime date, EpisodeHistoryEventType? eventType = null, [FromQuery] HistorySubresource[]? includeSubresources = null)
    {
        var includeGame = includeSubresources.Contains(HistorySubresource.Game);
        var includeEpisode = includeSubresources.Contains(HistorySubresource.Episode);

        return TypedResults.Ok(_historyService.Since(date, eventType).Select(h => MapToResource(h, includeGame, includeEpisode)).ToList());
    }

    [HttpGet("game")]
    [Produces("application/json")]
    public Ok<List<HistoryResource>> GetGameHistory(int gameId, EpisodeHistoryEventType? eventType = null, [FromQuery] HistorySubresource[]? includeSubresources = null)
    {
        var game = _gameService.GetGame(gameId);
        var includeGame = includeSubresources.Contains(HistorySubresource.Game);
        var includeEpisode = includeSubresources.Contains(HistorySubresource.Episode);

        return TypedResults.Ok(_historyService.GetBySeries(gameId, eventType).Select(h =>
        {
            h.Series = game;

            return MapToResource(h, includeGame, includeEpisode);
        }).ToList());
    }

    [HttpGet("season")]
    [Produces("application/json")]
    public Ok<List<HistoryResource>> GetSeasonHistory(int gameId, int seasonNumber, EpisodeHistoryEventType? eventType = null, [FromQuery] HistorySubresource[]? includeSubresources = null)
    {
        var game = _gameService.GetGame(gameId);
        var includeGame = includeSubresources.Contains(HistorySubresource.Game);
        var includeEpisode = includeSubresources.Contains(HistorySubresource.Episode);

        return TypedResults.Ok(_historyService.GetBySeason(gameId, seasonNumber, eventType).Select(h =>
        {
            h.Series = game;

            return MapToResource(h, includeGame, includeEpisode);
        }).ToList());
    }

    [HttpGet("episode")]
    [Produces("application/json")]
    public Ok<List<HistoryResource>> GetEpisodeHistory(int episodeId, EpisodeHistoryEventType? eventType = null, [FromQuery] HistorySubresource[]? includeSubresources = null)
    {
        var episode = _episodeService.GetContent(episodeId);
        var game = _gameService.GetGame(episode.GameId);
        var includeGame = includeSubresources.Contains(HistorySubresource.Game);
        var includeEpisode = includeSubresources.Contains(HistorySubresource.Episode);

        return TypedResults.Ok(_historyService.GetByEpisode(episodeId, eventType)
            .Select(h =>
            {
                h.Series = game;
                h.Episode = episode;

                return MapToResource(h, includeGame, includeEpisode);
            }).ToList());
    }

    [HttpPost("failed/{id:int}")]
    public NoContent MarkAsFailed([FromRoute] int id)
    {
        _failedDownloadService.MarkAsFailed(id);
        return TypedResults.NoContent();
    }
}
