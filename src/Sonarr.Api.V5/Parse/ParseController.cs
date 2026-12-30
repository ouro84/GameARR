using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.Download.Aggregation;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Platforms;
using Sonarr.Api.V5.Contents;
using Sonarr.Api.V5.CustomFormats;
using Sonarr.Api.V5.Games;
using Sonarr.Http;

namespace Sonarr.Api.V5.Parse;

[V5ApiController]
public class ParseController : Controller
{
    private readonly IParsingService _parsingService;
    private readonly IRemoteContentAggregationService _aggregationService;
    private readonly ICustomFormatCalculationService _formatCalculator;

    public ParseController(IParsingService parsingService,
                           IRemoteContentAggregationService aggregationService,
                           ICustomFormatCalculationService formatCalculator)
    {
        _parsingService = parsingService;
        _aggregationService = aggregationService;
        _formatCalculator = formatCalculator;
    }

    [HttpGet]
    [Produces("application/json")]
    public Ok<ParseResource> Parse(string? title, string? path)
    {
        if (title.IsNullOrWhiteSpace())
        {
            return TypedResults.Ok(new ParseResource
            {
                Title = title
            });
        }

        var parsedContentInfo = path.IsNotNullOrWhiteSpace() ? Parser.ParsePath(path) : GameReleaseParser.Parse(title);

        if (parsedContentInfo == null)
        {
            return TypedResults.Ok(new ParseResource
            {
                Title = title
            });
        }

        var remoteContent = _parsingService.Map(parsedContentInfo);

        if (remoteContent != null)
        {
            _aggregationService.Augment(remoteContent);

            remoteContent.CustomFormats = _formatCalculator.ParseCustomFormat(remoteContent, 0);
            remoteContent.CustomFormatScore = remoteContent.Game?.QualityProfile?.Value.CalculateCustomFormatScore(remoteContent.CustomFormats) ?? 0;

            return TypedResults.Ok(new ParseResource
            {
                Title = title,
                ParsedContentInfo = parsedContentInfo,
                PlatformName = parsedContentInfo.PlatformKey == null ? null : PlatformCatalog.GetByKey(parsedContentInfo.PlatformKey).Name,
                Game = remoteContent.Game?.ToResource(),
                Contents = remoteContent.Contents.ToResource(),
                Languages = remoteContent.Languages,
                CustomFormats = remoteContent.CustomFormats?.ToResource(false),
                CustomFormatScore = remoteContent.CustomFormatScore
            });
        }
        else
        {
            return TypedResults.Ok(new ParseResource
            {
                Title = title,
                ParsedContentInfo = parsedContentInfo
            });
        }
    }
}
