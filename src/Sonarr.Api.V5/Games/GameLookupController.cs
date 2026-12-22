using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.ImportLists.Exclusions;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaCover;
using NzbDrone.Core.MetadataSource;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Parser;
using NzbDrone.Core.SeriesStats;
using NzbDrone.Core.Tv;
using Sonarr.Http;
using Sonarr.Http.REST;

namespace Sonarr.Api.V5.Games;

[V5ApiController("game/lookup")]
public class GameLookupController : Controller
{
    private readonly ISearchForNewSeries _searchProxy;
    private readonly IBuildFileNames _fileNameBuilder;
    private readonly IMapCoversToLocal _coverMapper;
    private readonly IImportListExclusionService _importListExclusionService;
    private readonly IConfigService _configService;

    public GameLookupController(ISearchForNewSeries searchProxy, IBuildFileNames fileNameBuilder, IMapCoversToLocal coverMapper, IImportListExclusionService importListExclusionService, IConfigService configService)
    {
        _searchProxy = searchProxy;
        _fileNameBuilder = fileNameBuilder;
        _coverMapper = coverMapper;
        _importListExclusionService = importListExclusionService;
        _configService = configService;
    }

    [HttpGet]
    [Produces("application/json")]
    public Ok<IEnumerable<GameResource>> Search([FromQuery] string term, [FromQuery] int? language = null)
    {
        var languageId = language ?? _configService.PreferredMetadataLanguage;
        var searchLanguage = Language.All.FirstOrDefault(l => l.Id == languageId);

        if (searchLanguage == null || IsoLanguages.Get(searchLanguage) == null)
        {
            throw new BadRequestException($"Invalid language: {languageId}");
        }

        var tvDbResults = _searchProxy.SearchForNewSeries(term, searchLanguage);
        return TypedResults.Ok(MapToResource(tvDbResults));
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
            resource.Statistics = new SeriesStatistics().ToResource(resource.Seasons);
            resource.IsExcluded = _importListExclusionService.FindByTvdbId(game.TvdbId) is not null;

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
