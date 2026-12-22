using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.Tags;
using NzbDrone.Core.Tv;
using NzbDrone.SignalR;
using Sonarr.Api.V5.Episodes;
using Sonarr.Http;

namespace Sonarr.Api.V5.Calendar
{
    [V5ApiController]
    public class CalendarController : EpisodeControllerWithSignalR
    {
        private readonly ITagService _tagService;

        public CalendarController(IBroadcastSignalRMessage signalR,
                            IContentService episodeService,
                            IGameService gameService,
                            IUpgradableSpecification qualityUpgradableSpecification,
                            ITagService tagService,
                            ICustomFormatCalculationService formatCalculator)
            : base(episodeService, gameService, qualityUpgradableSpecification, formatCalculator, signalR)
        {
            _tagService = tagService;
        }

        [HttpGet]
        [Produces("application/json")]
        public Ok<List<EpisodeResource>> GetCalendar(DateTime? start, DateTime? end, bool includeUnmonitored = false, string tags = "", [FromQuery] CalendarSubresource[]? includeSubresources = null)
        {
            var startUse = start ?? DateTime.Today;
            var endUse = end ?? DateTime.Today.AddDays(2);
            var episodes = _episodeService.ContentsBetweenDates(startUse, endUse, includeUnmonitored);
            var gamesById = _gameService.FindGames(episodes.Select(e => e.GameId).Distinct()).ToDictionary(s => s.Id);
            var parsedTags = new List<int>();
            var result = new List<Content>();

            if (tags.IsNotNullOrWhiteSpace())
            {
                parsedTags.AddRange(tags.Split(',').Select(_tagService.GetTag).Select(t => t.Id));
            }

            foreach (var episode in episodes)
            {
                if (!gamesById.TryGetValue(episode.GameId, out var game))
                {
                    continue;
                }

                if (parsedTags.Any() && parsedTags.None(game.Tags.Contains))
                {
                    continue;
                }

                episode.Game = game;

                result.Add(episode);
            }

            var includeGame = includeSubresources.Contains(CalendarSubresource.Game);
            var includeEpisodeFile = includeSubresources.Contains(CalendarSubresource.EpisodeFile);
            var includeEpisodeImages = includeSubresources.Contains(CalendarSubresource.Images);

            var resources = MapToResource(result, includeGame, includeEpisodeFile, includeEpisodeImages);

            return TypedResults.Ok(resources.OrderBy(e => e.AirDateUtc).ToList());
        }
    }
}
