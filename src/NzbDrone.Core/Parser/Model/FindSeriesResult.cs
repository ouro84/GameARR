using System.Collections.Generic;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Parser.Model
{
    public class FindSeriesResult
    {
        public Game Series { get; set; }
        public SeriesMatchType MatchType { get; set; }
        public List<Game> AmbiguousSeries { get; set; } = new List<Game>();

        public FindSeriesResult(Game series, SeriesMatchType matchType)
        {
            Series = series;
            MatchType = matchType;
        }
    }

    public enum SeriesMatchType
    {
        Unknown = 0,
        Title = 1,
        Alias = 2,
        Id = 3
    }
}
