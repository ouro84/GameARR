using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.Platforms;
using NzbDrone.Core.Tags;
using NzbDrone.Core.Tv;
using NzbDrone.SignalR;
using Sonarr.Api.V5.Contents;
using Sonarr.Http;

namespace Sonarr.Api.V5.Calendar
{
    [V5ApiController]
    public class CalendarController : ContentControllerWithSignalR
    {
        private readonly ITagService _tagService;

        public CalendarController(IBroadcastSignalRMessage signalR,
                            IContentService contentService,
                            IGameService gameService,
                            IUpgradableSpecification upgradableSpecification,
                            ITagService tagService,
                            ICustomFormatCalculationService formatCalculator,
                            IPlatformService platformService,
                            IPlatformPathService platformPathService)
            : base(contentService, gameService, upgradableSpecification, formatCalculator, platformService, platformPathService, signalR)
        {
            _tagService = tagService;
        }

        [HttpGet]
        [Produces("application/json")]
        public Ok<List<ContentResource>> GetCalendar(DateTime? start, DateTime? end, bool includeUnmonitored = false, string tags = "", [FromQuery] CalendarSubresource[]? includeSubresources = null)
        {
            var startUse = start ?? DateTime.Today;
            var endUse = end ?? DateTime.Today.AddDays(2);
            var contents = _contentService.ContentsBetweenDates(startUse, endUse, includeUnmonitored);
            var gamesById = _gameService.FindGames(contents.Select(e => e.GameId).Distinct()).ToDictionary(s => s.Id);
            var parsedTags = new List<int>();
            var result = new List<Content>();

            if (tags.IsNotNullOrWhiteSpace())
            {
                parsedTags.AddRange(tags.Split(',').Select(_tagService.GetTag).Select(t => t.Id));
            }

            foreach (var content in contents)
            {
                if (!gamesById.TryGetValue(content.GameId, out var game))
                {
                    continue;
                }

                if (parsedTags.Any() && parsedTags.None(game.Tags.Contains))
                {
                    continue;
                }

                content.Game = game;

                result.Add(content);
            }

            var includeGame = includeSubresources.Contains(CalendarSubresource.Game);
            var includeContentFile = includeSubresources.Contains(CalendarSubresource.ContentFile);
            var includeContentImages = includeSubresources.Contains(CalendarSubresource.Images);

            var resources = MapToResource(result, includeGame, includeContentFile, includeContentImages);

            return TypedResults.Ok(resources.OrderBy(e => e.ReleaseDate).ToList());
        }
    }
}
