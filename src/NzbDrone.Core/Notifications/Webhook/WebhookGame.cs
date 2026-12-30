using System.Collections.Generic;
using System.Linq;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Notifications.Webhook
{
    public class WebhookGame
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public string TitleSlug { get; set; }
        public string Path { get; set; }
        public int IgdbId { get; set; }
        public int Year { get; set; }
        public List<string> Genres { get; set; }
        public List<WebhookImage> Images { get; set; }
        public List<string> Tags { get; set; }
        public Language OriginalLanguage { get; set; }
        public string OriginalCountry { get; set; }

        public WebhookGame()
        {
        }

        public WebhookGame(Game game, List<string> tags)
        {
            Id = game.Id;
            Title = game.Title;
            TitleSlug = game.TitleSlug;
            Path = game.Path;
            IgdbId = game.IgdbId;
            Year = game.Year;
            Genres = game.Genres;
            Images = game.Images.Select(i => new WebhookImage(i)).ToList();
            Tags = tags;
            OriginalLanguage = game.OriginalLanguage;
            OriginalCountry = game.OriginalCountry;
        }
    }
}
