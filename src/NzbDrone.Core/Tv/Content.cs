using System;
using System.Collections.Generic;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.MediaFiles;

namespace NzbDrone.Core.Tv
{
    public class Content : ModelBase, IComparable
    {
        public Content()
        {
            Images = new List<MediaCover.MediaCover>();
        }

        public const string AIR_DATE_FORMAT = "yyyy-MM-dd";

        public int GameId { get; set; }
        public int TvdbId { get; set; }
        public int EpisodeFileId { get; set; }
        public int PlatformId { get; set; }
        public int ContentNumber { get; set; }
        public string Title { get; set; }
        public string AirDate { get; set; }
        public DateTime? ReleaseDate { get; set; }
        public string Overview { get; set; }
        public bool Monitored { get; set; }
        public int? AbsoluteEpisodeNumber { get; set; }
        public int? AiredAfterSeasonNumber { get; set; }
        public int? AiredBeforeSeasonNumber { get; set; }
        public int? AiredBeforeEpisodeNumber { get; set; }
        public Ratings Ratings { get; set; }
        public List<MediaCover.MediaCover> Images { get; set; }
        public DateTime? LastSearchTime { get; set; }
        public int Runtime { get; set; }
        public string FinaleType { get; set; }

        public string GameTitle { get; private set; }

        public LazyLoaded<EpisodeFile> EpisodeFile { get; set; }

        public Game Game { get; set; }

        public bool HasFile => EpisodeFileId > 0;
        public bool AbsoluteEpisodeNumberAdded { get; set; }

        public override string ToString()
        {
            return string.Format("[{0}]{1}", Id, Title.NullSafe());
        }

        public int CompareTo(object obj)
        {
            var other = (Content)obj;

            if (PlatformId > other.PlatformId)
            {
                return 1;
            }

            if (PlatformId < other.PlatformId)
            {
                return -1;
            }

            if (ContentNumber > other.ContentNumber)
            {
                return 1;
            }

            if (ContentNumber < other.ContentNumber)
            {
                return -1;
            }

            return 0;
        }
    }
}
