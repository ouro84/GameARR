using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Tv;
using Sonarr.Http;

namespace Sonarr.Api.V5.Games;

[V5ApiController("game")]
public class GameFolderController : Controller
{
    private readonly IGameService _gameService;
    private readonly IGameTranslationService _gameTranslationService;
    private readonly IBuildFileNames _fileNameBuilder;

    public GameFolderController(IGameService gameService, IGameTranslationService gameTranslationService, IBuildFileNames fileNameBuilder)
    {
        _gameService = gameService;
        _gameTranslationService = gameTranslationService;
        _fileNameBuilder = fileNameBuilder;
    }

    [HttpGet("{id:int}/folder")]
    [Produces("application/json")]
    public Ok<GameFolderResource> GetFolder([FromRoute] int id, [FromQuery] int? language = null)
    {
        var game = _gameService.GetGame(id);
        var gameLanguage = language.HasValue
            ? Language.All.FirstOrDefault(l => l.Id == language.Value) ?? game.Language
            : game.Language;

        var title = game.Title;

        if (gameLanguage != game.Language)
        {
            var translation = _gameTranslationService.GetTranslations(id)
                .FirstOrDefault(t => t.Language == gameLanguage);

            if (translation?.Title.IsNotNullOrWhiteSpace() == true)
            {
                title = translation.Title;
            }
        }

        var folder = _fileNameBuilder.GetSeriesFolder(game, title);

        return TypedResults.Ok(new GameFolderResource
        {
            Language = gameLanguage,
            Folder = folder
        });
    }
}
