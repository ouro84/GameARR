using System.Net;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.Datastore.Events;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.Exceptions;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Tv;
using NzbDrone.SignalR;
using Sonarr.Http;
using Sonarr.Http.REST;
using Sonarr.Http.REST.Attributes;
using BadRequestException = Sonarr.Http.REST.BadRequestException;

namespace Sonarr.Api.V5.ContentFiles;

[V5ApiController]
public class ContentFileController : RestControllerWithSignalR<ContentFileResource, EpisodeFile>,
                             IHandle<EpisodeFileAddedEvent>,
                             IHandle<EpisodeFileDeletedEvent>
{
    private readonly IMediaFileService _mediaFileService;
    private readonly IDeleteMediaFiles _mediaFileDeletionService;
    private readonly IGameService _gameService;
    private readonly ICustomFormatCalculationService _formatCalculator;
    private readonly IUpgradableSpecification _upgradableSpecification;

    public ContentFileController(IBroadcastSignalRMessage signalRBroadcaster,
                         IMediaFileService mediaFileService,
                         IDeleteMediaFiles mediaFileDeletionService,
                         IGameService gameService,
                         ICustomFormatCalculationService formatCalculator,
                         IUpgradableSpecification upgradableSpecification)
        : base(signalRBroadcaster)
    {
        _mediaFileService = mediaFileService;
        _mediaFileDeletionService = mediaFileDeletionService;
        _gameService = gameService;
        _formatCalculator = formatCalculator;
        _upgradableSpecification = upgradableSpecification;
    }

    protected override ContentFileResource GetResourceById(int id)
    {
        var contentFile = _mediaFileService.Get(id);
        var game = _gameService.GetGame(contentFile.SeriesId);

        var resource = contentFile.ToResource(game, _upgradableSpecification, _formatCalculator);

        return resource;
    }

    [HttpGet]
    [Produces("application/json")]
    public Results<Ok<List<ContentFileResource>>, BadRequest> GetContentFiles(int? gameId, [FromQuery] List<int>? contentFileIds)
    {
        if (!gameId.HasValue && contentFileIds?.Any() == false)
        {
            throw new BadRequestException("gameId or contentFileIds must be provided");
        }

        if (gameId.HasValue)
        {
            var game = _gameService.GetGame(gameId.Value);
            var files = _mediaFileService.GetFilesBySeries(gameId.Value);

            if (files == null)
            {
                return TypedResults.Ok(new List<ContentFileResource>());
            }

            return TypedResults.Ok(files.ConvertAll(e => e.ToResource(game, _upgradableSpecification, _formatCalculator)));
        }
        else
        {
            var contentFiles = _mediaFileService.Get(contentFileIds);

            return TypedResults.Ok(contentFiles.GroupBy(e => e.SeriesId)
                               .SelectMany(f => f.ToList()
                                                 .ConvertAll(e => e.ToResource(_gameService.GetGame(f.Key), _upgradableSpecification, _formatCalculator)))
                               .ToList());
        }
    }

    [RestPutById]
    [Consumes("application/json")]
    public Results<Accepted<ContentFileResource>, NotFound> SetQuality([FromBody] ContentFileResource contentFileResource)
    {
        var contentFile = _mediaFileService.Get(contentFileResource.Id);
        contentFile.Quality = contentFileResource.Quality;

        if (contentFileResource.SceneName != null && SceneChecker.IsSceneTitle(contentFileResource.SceneName))
        {
            contentFile.SceneName = contentFileResource.SceneName;
        }

        if (contentFileResource.ReleaseGroup != null)
        {
            contentFile.ReleaseGroup = contentFileResource.ReleaseGroup;
        }

        _mediaFileService.Update(contentFile);
        return TypedAccepted(contentFile.Id);
    }

    [RestDeleteById]
    public Results<NoContent, NotFound> DeleteContentFile(int id)
    {
        var contentFile = _mediaFileService.Get(id);

        if (contentFile == null)
        {
            throw new NzbDroneClientException(HttpStatusCode.NotFound, "Content file not found");
        }

        var game = _gameService.GetGame(contentFile.SeriesId);

        _mediaFileDeletionService.DeleteEpisodeFile(game, contentFile);

        return TypedResults.NoContent();
    }

    [HttpDelete("bulk")]
    [Consumes("application/json")]
    public NoContent DeleteContentFiles([FromBody] ContentFileListResource resource)
    {
        var contentFiles = _mediaFileService.GetFiles(resource.ContentFileIds);
        var game = _gameService.GetGame(contentFiles.First().SeriesId);

        foreach (var contentFile in contentFiles)
        {
            _mediaFileDeletionService.DeleteEpisodeFile(game, contentFile);
        }

        return TypedResults.NoContent();
    }

    [HttpPut("bulk")]
    [Consumes("application/json")]
    public Ok<List<ContentFileResource>> SetPropertiesBulk([FromBody] List<ContentFileResource> resources)
    {
        var contentFiles = _mediaFileService.GetFiles(resources.Select(r => r.Id));

        foreach (var contentFile in contentFiles)
        {
            var resourceContentFile = resources.Single(r => r.Id == contentFile.Id);

            if (resourceContentFile.Languages != null)
            {
                // Don't allow user to set files with 'Original' language
                contentFile.Languages = resourceContentFile.Languages.Where(l => l != null && l != Language.Original).ToList();
            }

            if (resourceContentFile.Quality != null)
            {
                contentFile.Quality = resourceContentFile.Quality;
            }

            if (resourceContentFile.SceneName != null && SceneChecker.IsSceneTitle(resourceContentFile.SceneName))
            {
                contentFile.SceneName = resourceContentFile.SceneName;
            }

            if (resourceContentFile.ReleaseGroup != null)
            {
                contentFile.ReleaseGroup = resourceContentFile.ReleaseGroup;
            }

            if (resourceContentFile.IndexerFlags.HasValue)
            {
                contentFile.IndexerFlags = (IndexerFlags)resourceContentFile.IndexerFlags;
            }

            if (resourceContentFile.ReleaseType != null)
            {
                contentFile.ReleaseType = (ReleaseType)resourceContentFile.ReleaseType;
            }
        }

        _mediaFileService.Update(contentFiles);

        var game = _gameService.GetGame(contentFiles.First().SeriesId);

        return TypedResults.Ok(contentFiles.ConvertAll(f => f.ToResource(game, _upgradableSpecification, _formatCalculator)));
    }

    [NonAction]
    public void Handle(EpisodeFileAddedEvent message)
    {
        BroadcastResourceChange(ModelAction.Updated, message.EpisodeFile.Id);
    }

    [NonAction]
    public void Handle(EpisodeFileDeletedEvent message)
    {
        BroadcastResourceChange(ModelAction.Deleted, message.EpisodeFile.Id);
    }
}
