using Ical.Net;
using Ical.Net.CalendarComponents;
using Ical.Net.DataTypes;
using Ical.Net.Serialization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Tags;
using NzbDrone.Core.Tv;
using Sonarr.Http;

namespace Sonarr.Api.V5.Calendar;

[V5FeedController("calendar")]
public class CalendarFeedController : Controller
{
    private readonly IContentService _episodeService;
    private readonly IGameService _gameService;
    private readonly ITagService _tagService;

    public CalendarFeedController(IContentService episodeService, IGameService gameService, ITagService tagService)
    {
        _episodeService = episodeService;
        _gameService = gameService;
        _tagService = tagService;
    }

    [HttpGet("Sonarr.ics")]
    public Results<ContentHttpResult, NoContent> GetCalendarFeed(int pastDays = 7, int futureDays = 28, string tags = "", bool unmonitored = false, bool asAllDay = false)
    {
        var start = DateTime.Today.AddDays(-pastDays);
        var end = DateTime.Today.AddDays(futureDays);
        var parsedTags = new List<int>();

        if (tags.IsNotNullOrWhiteSpace())
        {
            parsedTags.AddRange(tags.Split(',').Select(_tagService.GetTag).Select(t => t.Id));
        }

        var episodes = _episodeService.ContentsBetweenDates(start, end, unmonitored);
        var gamesById = _gameService.FindGames(episodes.Select(e => e.GameId).Distinct()).ToDictionary(s => s.Id);
        var calendar = new Ical.Net.Calendar
        {
            ProductId = "-//sonarr.tv//Sonarr//EN"
        };

        var calendarName = "Sonarr TV Schedule";
        calendar.AddProperty(new CalendarProperty("NAME", calendarName));
        calendar.AddProperty(new CalendarProperty("X-WR-CALNAME", calendarName));

        foreach (var episode in episodes.OrderBy(v => v.ReleaseDate!.Value))
        {
            if (!gamesById.TryGetValue(episode.GameId, out var game))
            {
                continue;
            }

            if (parsedTags.Any() && parsedTags.None(game.Tags.Contains))
            {
                continue;
            }

            var occurrence = calendar.Create<CalendarEvent>();
            occurrence.Uid = "NzbDrone_episode_" + episode.Id;
            occurrence.Status = episode.HasFile ? EventStatus.Confirmed : EventStatus.Tentative;
            occurrence.Description = episode.Overview;
            occurrence.Categories = new List<string>() { game.Network };

            if (asAllDay)
            {
                occurrence.Start = new CalDateTime(episode.ReleaseDate!.Value, false);
            }
            else
            {
                occurrence.Start = new CalDateTime(episode.ReleaseDate!.Value, true);
                occurrence.End = new CalDateTime(episode.ReleaseDate.Value.AddMinutes(game.Runtime), true);
            }

            occurrence.Summary = $"{game.Title} - {episode.PlatformId}x{episode.ContentNumber:00} - {episode.Title}";
        }

        var serializer = new SerializerFactory().Build(calendar.GetType(), new SerializationContext()) as IStringSerializer;
        var icalendar = serializer?.SerializeToString(calendar);

        return icalendar is null ? TypedResults.NoContent() : TypedResults.Content(icalendar, "text/calendar");
    }
}
