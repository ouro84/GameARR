using Microsoft.AspNetCore.Mvc;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.Datastore.Events;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.Download;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Platforms;
using NzbDrone.Core.Tv;
using NzbDrone.SignalR;
using Sonarr.Api.V5.ContentFiles;
using Sonarr.Api.V5.Games;
using Sonarr.Http.REST;

namespace Sonarr.Api.V5.Contents;

public abstract class ContentControllerWithSignalR : RestControllerWithSignalR<ContentResource, Content>,
                                                     IHandle<ContentGrabbedEvent>,
                                                     IHandle<ContentImportedEvent>,
                                                     IHandle<ContentFileDeletedEvent>
{
    protected readonly IContentService _contentService;
    protected readonly IGameService _gameService;
    protected readonly IUpgradableSpecification _upgradableSpecification;
    protected readonly ICustomFormatCalculationService _formatCalculator;
    protected readonly IPlatformService _platformService;
    private readonly IPlatformPathService _platformPathService;

    protected ContentControllerWithSignalR(IContentService contentService,
                                       IGameService gameService,
                                       IUpgradableSpecification upgradableSpecification,
                                       ICustomFormatCalculationService formatCalculator,
                                       IPlatformService platformService,
                                       IPlatformPathService platformPathService,
                                       IBroadcastSignalRMessage signalRBroadcaster)
        : base(signalRBroadcaster)
    {
        _contentService = contentService;
        _gameService = gameService;
        _upgradableSpecification = upgradableSpecification;
        _formatCalculator = formatCalculator;
        _platformService = platformService;
        _platformPathService = platformPathService;
    }

    protected ContentControllerWithSignalR(IContentService contentService,
                                       IGameService gameService,
                                       IUpgradableSpecification upgradableSpecification,
                                       ICustomFormatCalculationService formatCalculator,
                                       IPlatformService platformService,
                                       IPlatformPathService platformPathService,
                                       IBroadcastSignalRMessage signalRBroadcaster,
                                       string resource)
        : base(signalRBroadcaster)
    {
        _contentService = contentService;
        _gameService = gameService;
        _upgradableSpecification = upgradableSpecification;
        _formatCalculator = formatCalculator;
        _platformService = platformService;
        _platformPathService = platformPathService;
    }

    protected override ContentResource GetResourceById(int id)
    {
        var content = _contentService.GetContent(id);
        var resource = MapToResource(content, true, true, true);
        return resource;
    }

    private ContentFileResource? MapToResource(ContentFile? contentFile, Game game)
    {
        return contentFile?.ToResource(game, _platformService.GetById(contentFile.PlatformId).PreferenceProfile, _upgradableSpecification, _formatCalculator, _platformPathService);
    }

    protected ContentResource MapToResource(Content content, bool includeGame, bool includeContentFile, bool includeImages)
    {
        var resource = content.ToResource();

        if (includeGame || includeContentFile || includeImages)
        {
            var game = content.Game ?? _gameService.GetGame(content.GameId);

            if (includeGame)
            {
                resource.Game = game.ToResource();
            }

            if (includeContentFile && content.ContentFileId != 0)
            {
                resource.ContentFile = MapToResource(content.ContentFile.Value, game);
            }

            if (includeImages)
            {
                resource.Images = content.Images;
            }
        }

        return resource;
    }

    protected List<ContentResource> MapToResource(List<Content> contents, bool includeGame, bool includeContentFile, bool includeImages)
    {
        var result = contents.ToResource();

        if (includeGame || includeContentFile || includeImages)
        {
            var gamesById = new Dictionary<int, Game>();
            for (var i = 0; i < contents.Count; i++)
            {
                var content = contents[i];
                var resource = result[i];

                var game = content.Game ?? gamesById.GetValueOrDefault(contents[i].GameId) ?? _gameService.GetGame(contents[i].GameId);
                gamesById[game.Id] = game;

                if (includeGame)
                {
                    resource.Game = game.ToResource();
                }

                if (includeContentFile && content.ContentFileId != 0)
                {
                    resource.ContentFile = MapToResource(content.ContentFile.Value, game);
                }

                if (includeImages)
                {
                    resource.Images = content.Images;
                }
            }
        }

        return result;
    }

    [NonAction]
    public void Handle(ContentGrabbedEvent message)
    {
        foreach (var content in message.RemoteContent.Contents)
        {
            var resource = content.ToResource();
            resource.Grabbed = true;

            BroadcastResourceChange(ModelAction.Updated, resource);
        }
    }

    [NonAction]
    public void Handle(ContentImportedEvent message)
    {
        foreach (var content in message.ContentInfo.Contents)
        {
            BroadcastResourceChange(ModelAction.Updated, content.Id);
        }
    }

    [NonAction]
    public void Handle(ContentFileDeletedEvent message)
    {
        foreach (var content in message.ContentFile.Contents.Value)
        {
            BroadcastResourceChange(ModelAction.Updated, content.Id);
        }
    }
}
