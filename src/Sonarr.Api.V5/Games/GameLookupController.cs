using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using NzbDrone.Core.GameStats;
using NzbDrone.Core.ImportLists.Exclusions;
using NzbDrone.Core.MediaCover;
using NzbDrone.Core.MetadataSource;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Tv;
using Sonarr.Http;

namespace Sonarr.Api.V5.Games;

[V5ApiController("game/lookup")]
public class GameLookupController : Controller
{
    private readonly ISearchForNewGame _gameSearchService;
    private readonly IBuildFileNames _fileNameBuilder;
    private readonly IMapCoversToLocal _coverMapper;
    private readonly IImportListExclusionService _importListExclusionService;

    public GameLookupController(ISearchForNewGame gameSearchService, IBuildFileNames fileNameBuilder, IMapCoversToLocal coverMapper, IImportListExclusionService importListExclusionService)
    {
        _gameSearchService = gameSearchService;
        _fileNameBuilder = fileNameBuilder;
        _coverMapper = coverMapper;
        _importListExclusionService = importListExclusionService;
    }

    [HttpGet]
    [Produces("application/json")]
    public Ok<IEnumerable<GameResource>> Search([FromQuery] string term)
    {
        return TypedResults.Ok(MapToResource(_gameSearchService.SearchForNewGame(term)));
    }

    private IEnumerable<GameResource> MapToResource(IEnumerable<Game> games)
    {
        foreach (var game in games)
        {
            var resource = game.ToResource();

            _coverMapper.ConvertToLocalUrls(resource.Id, resource.Images, resource.Added);

            var poster = game.Images.FirstOrDefault(c => c.CoverType == MediaCoverTypes.Poster);

            if (poster != null)
            {
                resource.RemotePoster = poster.RemoteUrl;
            }

            resource.Folder = _fileNameBuilder.GetSeriesFolder(game);
            resource.Folders = [];
            resource.Statistics = new GameStatistics().ToResource(resource.Ports);
            resource.IsExcluded = _importListExclusionService.FindByIgdbId(game.IgdbId) is not null;

            foreach (var translation in game.Translations)
            {
                resource.Folders.Add(new GameFolderResource
                {
                    Language = translation.Language,
                    Folder = _fileNameBuilder.GetSeriesFolder(game, translation.Title)
                });
            }

            yield return resource;
        }
    }
}
