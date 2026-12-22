using FluentValidation;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Tv;
using Sonarr.Http;

namespace Sonarr.Api.V5.Games;

[V5ApiController("game/editor")]
public class GameEditorController : Controller
{
    private readonly IGameService _gameService;
    private readonly GameEditorValidator _gameEditorValidator;

    public GameEditorController(IGameService gameService, GameEditorValidator gameEditorValidator)
    {
        _gameService = gameService;
        _gameEditorValidator = gameEditorValidator;
    }

    [HttpPut]
    [Consumes("application/json")]
    [Produces("application/json")]
    public Results<Ok<List<GameResource>>, BadRequest> SaveAll([FromBody] GameEditorResource resource)
    {
        var gamesToUpdate = _gameService.GetGames(resource.GameIds);

        foreach (var game in gamesToUpdate)
        {
            if (resource.Monitored.HasValue)
            {
                game.Monitored = resource.Monitored.Value;
            }

            if (resource.MonitorNewItems.HasValue)
            {
                game.MonitorNewItems = resource.MonitorNewItems.Value;
            }

            if (resource.QualityProfileId.HasValue)
            {
                game.QualityProfileId = resource.QualityProfileId.Value;
            }

            if (resource.SeasonFolder.HasValue)
            {
                game.SeasonFolder = resource.SeasonFolder.Value;
            }

            if (resource.RootFolderPath.IsNotNullOrWhiteSpace())
            {
                game.RootFolderPath = resource.RootFolderPath;
            }

            if (resource.Language != null)
            {
                game.Language = resource.Language;
            }

            if (resource.Tags != null)
            {
                var newTags = resource.Tags;
                var applyTags = resource.ApplyTags;

                switch (applyTags)
                {
                    case ApplyTags.Add:
                        newTags.ForEach(t => game.Tags.Add(t));
                        break;
                    case ApplyTags.Remove:
                        newTags.ForEach(t => game.Tags.Remove(t));
                        break;
                    case ApplyTags.Replace:
                        game.Tags = new HashSet<int>(newTags);
                        break;
                }
            }

            var validationResult = _gameEditorValidator.Validate(game);

            if (!validationResult.IsValid)
            {
                throw new ValidationException(validationResult.Errors);
            }
        }

        var updated = _gameService.UpdateGames(gamesToUpdate, resource.MoveFiles);

        return TypedResults.Ok(updated.ToResource());
    }

    [HttpDelete]
    [Consumes("application/json")]
    public NoContent DeleteGames([FromBody] GameEditorResource resource)
    {
        _gameService.DeleteGames(resource.GameIds, resource.DeleteFiles, resource.AddImportListExclusion);

        return TypedResults.NoContent();
    }
}
