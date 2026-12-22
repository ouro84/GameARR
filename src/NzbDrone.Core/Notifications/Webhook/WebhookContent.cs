using System;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Notifications.Webhook
{
    public class WebhookContent
    {
        public WebhookContent()
        {
        }

        public WebhookContent(Content content)
        {
            Id = content.Id;
            PlatformId = content.PlatformId;
            ContentNumber = content.ContentNumber;
            Title = content.Title;
            Overview = content.Overview;
            ReleaseDate = content.ReleaseDate;
            GameId = content.GameId;
            TvdbId = content.TvdbId;
        }

        public int Id { get; set; }
        public int ContentNumber { get; set; }
        public int PlatformId { get; set; }
        public string Title { get; set; }
        public string Overview { get; set; }
        public DateTime? ReleaseDate { get; set; }
        public int GameId { get; set; }
        public int TvdbId { get; set; }
    }
}
