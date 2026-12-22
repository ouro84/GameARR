using FluentValidation;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.TPL;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Datastore.Events;
using NzbDrone.Core.MediaCover;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Parser;
using NzbDrone.Core.RootFolders;
using NzbDrone.Core.SeriesStats;
using NzbDrone.Core.Tv;
using NzbDrone.Core.Tv.Events;
using NzbDrone.Core.Validation;
using NzbDrone.Core.Validation.Paths;
using NzbDrone.SignalR;
using Sonarr.Http;
using Sonarr.Http.REST;
using Sonarr.Http.REST.Attributes;

namespace Sonarr.Api.V5.Games;

[V5ApiController]
public class GameController : RestControllerWithSignalR<GameResource, Game>,
                            IHandle<EpisodeImportedEvent>,
                            IHandle<EpisodeFileDeletedEvent>,
                            IHandle<GameUpdatedEvent>,
                            IHandle<GameEditedEvent>,
                            IHandle<GameDeletedEvent>,
                            IHandle<SeriesRenamedEvent>,
                            IHandle<GameBulkEditedEvent>,
                            IHandle<MediaCoversUpdatedEvent>,
                            IHandle<GameContentsMonitoredChangedEvent>
{
    private readonly IGameService _gameService;
    private readonly IAddGameService _addGameService;
    private readonly ISeriesStatisticsService _gameStatisticsService;
    private readonly IGameTranslationService _gameTranslationService;
    private readonly IMapCoversToLocal _coverMapper;
    private readonly IRootFolderService _rootFolderService;

    private readonly LockByIdPool _gameLockPool = new();

    public GameController(IBroadcastSignalRMessage signalRBroadcaster,
                        IGameService gameService,
                        IAddGameService addGameService,
                        ISeriesStatisticsService gameStatisticsService,
                        IGameTranslationService gameTranslationService,
                        IMapCoversToLocal coverMapper,
                        IRootFolderService rootFolderService,
                        RootFolderValidator rootFolderValidator,
                        MappedNetworkDriveValidator mappedNetworkDriveValidator,
                        SeriesPathValidator gamePathValidator,
                        SeriesExistsValidator gameExistsValidator,
                        SeriesAncestorValidator gameAncestorValidator,
                        SystemFolderValidator systemFolderValidator,
                        QualityProfileExistsValidator qualityProfileExistsValidator,
                        RootFolderExistsValidator rootFolderExistsValidator,
                        GameFolderAsRootFolderValidator gameFolderAsRootFolderValidator)
        : base(signalRBroadcaster)
    {
        _gameService = gameService;
        _addGameService = addGameService;
        _gameStatisticsService = gameStatisticsService;
        _gameTranslationService = gameTranslationService;

        _coverMapper = coverMapper;
        _rootFolderService = rootFolderService;

        SharedValidator.RuleFor(s => s.Path).Cascade(CascadeMode.Stop)
            .IsValidPath()
            .SetValidator(rootFolderValidator)
            .SetValidator(mappedNetworkDriveValidator)
            .SetValidator(gamePathValidator)
            .SetValidator(gameAncestorValidator)
            .SetValidator(systemFolderValidator)
            .When(s => s.Path.IsNotNullOrWhiteSpace());

        PostValidator.RuleFor(s => s.Path).Cascade(CascadeMode.Stop)
            .NotEmpty()
            .IsValidPath()
            .When(s => s.RootFolderPath.IsNullOrWhiteSpace());
        PostValidator.RuleFor(s => s.RootFolderPath).Cascade(CascadeMode.Stop)
            .NotEmpty()
            .IsValidPath()
            .SetValidator(rootFolderExistsValidator)
            .SetValidator(gameFolderAsRootFolderValidator)
            .When(s => s.Path.IsNullOrWhiteSpace());

        PutValidator.RuleFor(s => s.Path).Cascade(CascadeMode.Stop)
            .NotEmpty()
            .IsValidPath();

        SharedValidator.RuleFor(s => s.QualityProfileId).Cascade(CascadeMode.Stop)
            .ValidId()
            .SetValidator(qualityProfileExistsValidator);

        SharedValidator.RuleFor(s => s.Language).Cascade(CascadeMode.Stop)
            .NotNull()
            .Must(l => IsoLanguages.Get(l!) != null)
            .WithMessage("Invalid Language value");

        PostValidator.RuleFor(s => s.Title).NotEmpty();
        PostValidator.RuleFor(s => s.TvdbId).GreaterThan(0).SetValidator(gameExistsValidator);
    }

    [HttpGet]
    [Produces("application/json")]
    public Ok<List<GameResource>> AllGames(int? tvdbId, [FromQuery] GameSubresource[]? includeSubresources = null)
    {
        var gameStats = _gameStatisticsService.SeriesStatistics();
        var gameResources = new List<GameResource>();
        var includeSeasonImages = includeSubresources.Contains(GameSubresource.SeasonImages);

        if (tvdbId.HasValue)
        {
            gameResources.AddIfNotNull(_gameService.FindByTvdbId(tvdbId.Value)?.ToResource(includeSeasonImages));
        }
        else
        {
            gameResources.AddRange(_gameService.GetAllGames().Select(s => s.ToResource(includeSeasonImages)));
        }

        MapCoversToLocal(gameResources.ToArray());
        LinkGameStatistics(gameResources, gameStats.ToDictionary(x => x.SeriesId));
        PopulateTranslations(gameResources);
        gameResources.ForEach(LinkRootFolderPath);

        return TypedResults.Ok(gameResources);
    }

    [NonAction]
    public override Results<Ok<GameResource>, NotFound> GetResourceByIdWithErrorHandler(int id)
    {
        return base.GetResourceByIdWithErrorHandler(id);
    }

    [RestGetById]
    [Produces("application/json")]
    public Results<Ok<GameResource>, NotFound> GetResourceByIdWithErrorHandler(int id, [FromQuery] GameSubresource[]? includeSubresources = null)
    {
        var includeSeasonImages = includeSubresources.Contains(GameSubresource.SeasonImages);

        try
        {
            var game = GetGameResourceById(id, includeSeasonImages);

            return game == null ? TypedResults.NotFound() : TypedResults.Ok(game);
        }
        catch (ModelNotFoundException)
        {
            return TypedResults.NotFound();
        }
    }

    protected override GameResource? GetResourceById(int id)
    {
        var includeSubresources = Request?.Query["includeSubresources"].Select(v =>
        {
            if (Enum.TryParse<GameSubresource>(v, true, out var enumValue))
            {
                return enumValue;
            }

            throw new BadRequestException($"The value '{v}' is not valid.");
        }) ?? [];

        var includeSeasonImages = includeSubresources.Contains(GameSubresource.SeasonImages);

        return GetGameResourceById(id, includeSeasonImages);
    }

    private GameResource? GetGameResourceById(int id, bool includeSeasonImages)
    {
        var game = _gameService.GetGame(id);

        return GetGameResource(game, includeSeasonImages);
    }

    [RestPostById]
    [Consumes("application/json")]
    [Produces("application/json")]
    public Results<Created<GameResource>, NotFound> AddGame([FromBody] GameResource gameResource)
    {
        var game = _addGameService.AddGame(gameResource.ToModel());

        return TypedCreated(game.Id);
    }

    [RestPutById]
    [Consumes("application/json")]
    [Produces("application/json")]
    public Results<Accepted<GameResource>, NotFound> UpdateGame([FromBody] GameResource gameResource, [FromQuery] bool moveFiles = false)
    {
        var game = _gameService.GetGame(gameResource.Id);
        var sourcePath = game.Path;
        var destinationPath = gameResource.Path;

        var model = gameResource.ToModel(game);

        _gameService.UpdateGame(model, sourcePath, destinationPath, moveFiles);

        return TypedAccepted(gameResource.Id);
    }

    [HttpPut("{id:int}/season")]
    [Consumes("application/json")]
    [Produces("application/json")]
    public Results<Ok<SeasonResource>, NotFound> UpdateSeasonMonitored([FromRoute] int id, [FromBody] SeasonResource seasonResource)
    {
        lock (_gameLockPool.GetLock(id))
        {
            var game = _gameService.GetGame(id);
            var season = game.Ports.FirstOrDefault(s => s.PlatformId == seasonResource.SeasonNumber);

            if (season == null)
            {
                return TypedResults.NotFound();
            }

            season.Monitored = seasonResource.Monitored;

            _gameService.UpdateGame(game);

            BroadcastResourceChange(ModelAction.Updated, GetGameResource(game, false)!);

            return TypedResults.Ok(season.ToResource());
        }
    }

    [RestDeleteById]
    public NoContent DeleteGame(int id, bool deleteFiles = false, bool addImportListExclusion = false)
    {
        _gameService.DeleteGames(new List<int> { id }, deleteFiles, addImportListExclusion);

        return TypedResults.NoContent();
    }

    private GameResource? GetGameResource(Game? game, bool includeSeasonImages)
    {
        if (game == null)
        {
            return null;
        }

        var resource = game.ToResource(includeSeasonImages);
        MapCoversToLocal(resource);
        FetchAndLinkGameStatistics(resource);
        PopulateTranslations(resource);
        LinkRootFolderPath(resource);

        return resource;
    }

    private void MapCoversToLocal(params GameResource[] gameResources)
    {
        foreach (var gameResource in gameResources)
        {
            _coverMapper.ConvertToLocalUrls(gameResource.Id, gameResource.Images, gameResource.Added);
        }
    }

    private void FetchAndLinkGameStatistics(GameResource resource)
    {
        LinkGameStatistics(resource, _gameStatisticsService.SeriesStatistics(resource.Id, resource.QualityProfileId));
    }

    private void LinkGameStatistics(List<GameResource> resources, Dictionary<int, SeriesStatistics> gameStatistics)
    {
        foreach (var game in resources)
        {
            if (gameStatistics.TryGetValue(game.Id, out var stats))
            {
                LinkGameStatistics(game, stats);
            }
        }
    }

    private void LinkGameStatistics(GameResource resource, SeriesStatistics gameStatistics)
    {
        // Only set last aired from statistics if it's missing from the game itself
        resource.LastAired ??= gameStatistics.LastAired;

        resource.PreviousAiring = gameStatistics.PreviousAiring;
        resource.NextAiring = gameStatistics.NextAiring;
        resource.Statistics = gameStatistics.ToResource(resource.Seasons);

        if (gameStatistics.SeasonStatistics != null)
        {
            foreach (var season in resource.Seasons)
            {
                season.Statistics = gameStatistics.SeasonStatistics?.SingleOrDefault(s => s.SeasonNumber == season.SeasonNumber)?.ToResource();
            }
        }
    }

    private void PopulateTranslations(List<GameResource> resources)
    {
        var translations = _gameTranslationService.GetTranslations()
            .GroupBy(t => t.GameId)
            .ToDictionary(g => g.Key, g => g.ToList());

        foreach (var resource in resources)
        {
            if (translations.TryGetValue(resource.Id, out var gameTranslations))
            {
                resource.Translations = gameTranslations
                    .Select(t => new GameTranslationResource
                    {
                        Language = t.Language,
                        Title = t.Title
                    })
                    .ToList();
            }
        }
    }

    private void PopulateTranslations(GameResource resource)
    {
        resource.Translations = _gameTranslationService.GetTranslations(resource.Id).ToResource();
    }

    private void LinkRootFolderPath(GameResource resource)
    {
        resource.RootFolderPath = _rootFolderService.GetBestRootFolderPath(resource.Path);
    }

    [NonAction]
    public void Handle(EpisodeImportedEvent message)
    {
        BroadcastResourceChange(ModelAction.Updated, message.ImportedEpisode.SeriesId);
    }

    [NonAction]
    public void Handle(EpisodeFileDeletedEvent message)
    {
        if (message.Reason == DeleteMediaFileReason.Upgrade)
        {
            return;
        }

        BroadcastResourceChange(ModelAction.Updated, message.EpisodeFile.SeriesId);
    }

    [NonAction]
    public void Handle(GameUpdatedEvent message)
    {
        BroadcastResourceChange(ModelAction.Updated, message.Game.Id);
    }

    [NonAction]
    public void Handle(GameEditedEvent message)
    {
        var resource = GetGameResource(message.Game, false);

        if (resource == null)
        {
            return;
        }

        resource.EpisodesChanged = message.ContentsChanged;
        BroadcastResourceChange(ModelAction.Updated, resource);
    }

    [NonAction]
    public void Handle(GameDeletedEvent message)
    {
        foreach (var game in message.Games)
        {
            var resource = GetGameResource(game, false);

            if (resource == null)
            {
                continue;
            }

            BroadcastResourceChange(ModelAction.Deleted, resource);
        }
    }

    [NonAction]
    public void Handle(SeriesRenamedEvent message)
    {
        BroadcastResourceChange(ModelAction.Updated, message.Series.Id);
    }

    [NonAction]
    public void Handle(GameBulkEditedEvent message)
    {
        foreach (var game in message.Games)
        {
            var resource = GetGameResource(game, false);

            if (resource == null)
            {
                continue;
            }

            BroadcastResourceChange(ModelAction.Updated, resource);
        }
    }

    [NonAction]
    public void Handle(MediaCoversUpdatedEvent message)
    {
        if (message.Updated)
        {
            BroadcastResourceChange(ModelAction.Updated, message.Series.Id);
        }
    }

    [NonAction]
    public void Handle(GameContentsMonitoredChangedEvent message)
    {
        foreach (var gameId in message.GameIds)
        {
            BroadcastResourceChange(ModelAction.Updated, gameId);
        }
    }
}
