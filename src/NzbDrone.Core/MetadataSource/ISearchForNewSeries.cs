using System.Collections.Generic;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.MetadataSource
{
    public interface ISearchForNewSeries
    {
        List<Game> SearchForNewSeries(string title, Language language);
        List<Game> SearchForNewSeriesByImdbId(string imdbId, Language language);
        List<Game> SearchForNewSeriesByAniListId(int aniListId, Language language);
        List<Game> SearchForNewSeriesByTmdbId(int tmdbId, Language language);
        List<Game> SearchForNewSeriesByMyAnimeListId(int malId, Language language);
    }
}
