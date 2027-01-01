using System.Net;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.Datastore.Events;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.Exceptions;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Platforms;
using NzbDrone.Core.Tv;
using NzbDrone.SignalR;
using Sonarr.Http;
using Sonarr.Http.REST;
using Sonarr.Http.REST.Attributes;
using BadRequestException = Sonarr.Http.REST.BadRequestException;

namespace Sonarr.Api.V5.ContentFiles;

[V5ApiController]
public class ContentFileController : RestControllerWithSignalR<ContentFileResource, ContentFile>,
                             IHandle<ContentFileAddedEvent>,
                             IHandle<ContentFileDeletedEvent>
{
    private readonly IMediaFileService _mediaFileService;
    private readonly IDeleteMediaFiles _mediaFileDeletionService;
    private readonly IUserUnlinkedElementService _userUnlinkedElementService;
    private readonly IGameService _gameService;
    private readonly ICustomFormatCalculationService _formatCalculator;
    private readonly IUpgradableSpecification _upgradableSpecification;
    private readonly IPlatformService _platformService;
    private readonly IPlatformPathService _platformPathService;

    public ContentFileController(IBroadcastSignalRMessage signalRBroadcaster,
                         IMediaFileService mediaFileService,
                         IDeleteMediaFiles mediaFileDeletionService,
                         IUserUnlinkedElementService userUnlinkedElementService,
                         IGameService gameService,
                         ICustomFormatCalculationService formatCalculator,
                         IUpgradableSpecification upgradableSpecification,
                         IPlatformService platformService,
                         IPlatformPathService platformPathService)
        : base(signalRBroadcaster)
    {
        _mediaFileService = mediaFileService;
        _mediaFileDeletionService = mediaFileDeletionService;
        _userUnlinkedElementService = userUnlinkedElementService;
        _gameService = gameService;
        _formatCalculator = formatCalculator;
        _upgradableSpecification = upgradableSpecification;
        _platformService = platformService;
        _platformPathService = platformPathService;
    }

    protected override ContentFileResource GetResourceById(int id)
    {
        var contentFile = _mediaFileService.Get(id);
        var game = _gameService.GetGame(contentFile.GameId);

        var resource = MapToResource(contentFile, game);

        return resource;
    }

    private ContentFileResource MapToResource(ContentFile contentFile, Game game)
    {
        return contentFile.ToResource(game, _platformService.GetById(contentFile.PlatformId).PreferenceProfile, _upgradableSpecification, _formatCalculator, _platformPathService);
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
            var files = _mediaFileService.GetFilesByGame(gameId.Value);

            if (files == null)
            {
                return TypedResults.Ok(new List<ContentFileResource>());
            }

            return TypedResults.Ok(files.ConvertAll(e => MapToResource(e, game)));
        }
        else
        {
            var contentFiles = _mediaFileService.Get(contentFileIds);

            return TypedResults.Ok(contentFiles.GroupBy(e => e.GameId)
                               .SelectMany(f => f.ToList()
                                                 .ConvertAll(e => MapToResource(e, _gameService.GetGame(f.Key))))
                               .ToList());
        }
    }

    [RestPutById]
    [Consumes("application/json")]
    public Results<Accepted<ContentFileResource>, NotFound> UpdateContentFile([FromBody] ContentFileResource contentFileResource)
    {
        var contentFile = _mediaFileService.Get(contentFileResource.Id);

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

        _mediaFileDeletionService.DeleteContentFile(contentFile);

        return TypedResults.NoContent();
    }

    [HttpDelete("bulk")]
    [Consumes("application/json")]
    public NoContent DeleteContentFiles([FromBody] ContentFileListResource resource)
    {
        ForEachFile(resource, _mediaFileDeletionService.DeleteContentFile);

        return TypedResults.NoContent();
    }

    // Takes the files from their Game, and leaves them where they are. Not an option of the deletion: once forgotten, it would
    // delete them.
    [HttpPost("unlink")]
    [Consumes("application/json")]
    public NoContent UnlinkContentFiles([FromBody] ContentFileListResource resource)
    {
        ForEachFile(resource, _userUnlinkedElementService.Unlink);

        return TypedResults.NoContent();
    }

    // A refusal does not stop the others
    private void ForEachFile(ContentFileListResource resource, Action<ContentFile> action)
    {
        var contentFiles = _mediaFileService.GetFiles(resource.ContentFileIds);

        var failures = new List<NzbDroneClientException>();

        foreach (var contentFile in contentFiles)
        {
            try
            {
                action(contentFile);
            }
            catch (NzbDroneClientException e)
            {
                failures.Add(e);
            }
        }

        if (failures.Any())
        {
            throw new NzbDroneClientException(failures.First().StatusCode, "{0}", string.Join(". ", failures.Select(e => e.Message)));
        }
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
                contentFile.Languages = resourceContentFile.Languages.Where(l => l != null).ToList();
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
        }

        _mediaFileService.Update(contentFiles);

        return TypedResults.Ok(contentFiles.ConvertAll(f => MapToResource(f, _gameService.GetGame(f.GameId))));
    }

    [NonAction]
    public void Handle(ContentFileAddedEvent message)
    {
        BroadcastResourceChange(ModelAction.Updated, message.ContentFile.Id);
    }

    [NonAction]
    public void Handle(ContentFileDeletedEvent message)
    {
        BroadcastResourceChange(ModelAction.Deleted, message.ContentFile.Id);
    }
}
