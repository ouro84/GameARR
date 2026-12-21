using System;

namespace NzbDrone.Core.MetadataSource.SkyHook.Resource
{
    public class EpisodeResource
    {
        public int TvdbId { get; set; }
        public int SeasonNumber { get; set; }
        public int EpisodeNumber { get; set; }
        public string Title { get; set; }
        public DateTime? AirDateUtc { get; set; }
        public int Runtime { get; set; }
        public RatingResource Rating { get; set; }
        public string Overview { get; set; }
        public string Image { get; set; }
    }
}
