using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Instrumentation.Extensions;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Parser
{
    public interface IParsingService
    {
        Series GetSeries(string title);
        FindSeriesResult GetSeriesMatch(string title);
        RemoteEpisode Map(ParsedEpisodeInfo parsedEpisodeInfo, int tvdbId, int tvRageId, string imdbId, int tmdbId, SearchCriteriaBase searchCriteria = null);
        RemoteEpisode Map(ParsedEpisodeInfo parsedEpisodeInfo, Series series);
        RemoteEpisode Map(ParsedEpisodeInfo parsedEpisodeInfo, int seriesId, IEnumerable<int> episodeIds);
        List<Content> GetEpisodes(ParsedEpisodeInfo parsedEpisodeInfo, Series series, bool sceneSource, SearchCriteriaBase searchCriteria = null);
        ParsedEpisodeInfo ParseSpecialEpisodeTitle(ParsedEpisodeInfo parsedEpisodeInfo, string releaseTitle, int tvdbId, int tvRageId, string imdbId, int tmdbId, SearchCriteriaBase searchCriteria = null);
        ParsedEpisodeInfo ParseSpecialEpisodeTitle(ParsedEpisodeInfo parsedEpisodeInfo, string releaseTitle, Series series);
    }

    public class ParsingService : IParsingService
    {
        private readonly IContentService _episodeService;
        private readonly ISeriesService _seriesService;
        private readonly Logger _logger;

        public ParsingService(IContentService episodeService,
                              ISeriesService seriesService,
                              Logger logger)
        {
            _episodeService = episodeService;
            _seriesService = seriesService;
            _logger = logger;
        }

        public Series GetSeries(string title)
        {
            return GetSeriesMatch(title).Series;
        }

        public FindSeriesResult GetSeriesMatch(string title)
        {
            var ambiguousSeries = new List<Series>();
            var result = FindSeriesByTitle(title, ambiguousSeries);

            if (result.Series == null && ambiguousSeries.Any())
            {
                _logger.Debug("Title {0} matches multiple series: {1}", title, string.Join(", ", ambiguousSeries));
                result.AmbiguousSeries = ambiguousSeries;
            }

            return result;
        }

        private FindSeriesResult FindSeriesByTitle(string title, List<Series> ambiguousSeries)
        {
            var parsedEpisodeInfo = Parser.ParseTitle(title);

            if (parsedEpisodeInfo == null)
            {
                return CreateResult(SelectTitleMatch(_seriesService.FindAllByTitle(title), ambiguousSeries), SeriesMatchType.Title);
            }

            var series = SelectTitleMatch(_seriesService.FindAllByTitle(parsedEpisodeInfo.SeriesTitle), ambiguousSeries);

            if (series == null && parsedEpisodeInfo.SeriesTitleInfo.AllTitles != null)
            {
                series = GetSeriesByAllTitles(parsedEpisodeInfo, ambiguousSeries);
            }

            if (series == null)
            {
                series = SelectTitleMatch(_seriesService.FindAllByTitle(parsedEpisodeInfo.SeriesTitleInfo.TitleWithoutYear, parsedEpisodeInfo.SeriesTitleInfo.Year), ambiguousSeries);
            }

            return CreateResult(series, SeriesMatchType.Title);
        }

        private static FindSeriesResult CreateResult(Series series, SeriesMatchType matchType)
        {
            return new FindSeriesResult(series, series == null ? SeriesMatchType.Unknown : matchType);
        }

        private Series GetSeriesByAllTitles(ParsedEpisodeInfo parsedEpisodeInfo, List<Series> ambiguousSeries)
        {
            var year = parsedEpisodeInfo.SeriesTitleInfo.Year;
            Series foundSeries = null;

            // Match each title individually, they must all resolve to the same tvdbid
            foreach (var title in parsedEpisodeInfo.SeriesTitleInfo.AllTitles)
            {
                Series series = null;

                if (year > 0)
                {
                    series = SelectTitleMatch(_seriesService.FindAllByTitle(title, year), ambiguousSeries);

                    // Fall back to title + year being part of the title, this will allow
                    // matching series with the same name that include the year in the title.
                    if (series == null)
                    {
                        series = SelectTitleMatch(_seriesService.FindAllByTitle($"{title} {year}"), ambiguousSeries);
                    }
                }
                else
                {
                    series = SelectTitleMatch(_seriesService.FindAllByTitle(title), ambiguousSeries);
                }

                if (series == null)
                {
                    _logger.Trace("Title {0} not matching any series.", title);
                    continue;
                }

                if (foundSeries != null && series.TvdbId != foundSeries.TvdbId)
                {
                    _logger.Trace("Title {0} both matches tvdbid {1} and {2}, no series selected.", parsedEpisodeInfo.SeriesTitle, foundSeries.TvdbId, series.TvdbId);
                    return null;
                }

                foundSeries ??= series;
            }

            return foundSeries;
        }

        public RemoteEpisode Map(ParsedEpisodeInfo parsedEpisodeInfo, int tvdbId, int tvRageId, string imdbId, int tmdbId, SearchCriteriaBase searchCriteria = null)
        {
            return Map(parsedEpisodeInfo, tvdbId, tvRageId, imdbId, tmdbId, null, searchCriteria);
        }

        public RemoteEpisode Map(ParsedEpisodeInfo parsedEpisodeInfo, Series series)
        {
            return Map(parsedEpisodeInfo, 0, 0, null, 0, series, null);
        }

        public RemoteEpisode Map(ParsedEpisodeInfo parsedEpisodeInfo, int seriesId, IEnumerable<int> episodeIds)
        {
            return new RemoteEpisode
                   {
                       ParsedEpisodeInfo = parsedEpisodeInfo,
                       Series = _seriesService.GetSeries(seriesId),
                       Episodes = _episodeService.GetEpisodes(episodeIds)
                   };
        }

        private RemoteEpisode Map(ParsedEpisodeInfo parsedEpisodeInfo, int tvdbId, int tvRageId, string imdbId, int tmdbId, Series series, SearchCriteriaBase searchCriteria)
        {
            var remoteEpisode = new RemoteEpisode
            {
                ParsedEpisodeInfo = parsedEpisodeInfo
            };

            var sceneSource = true;

            if (series == null)
            {
                var seriesMatch = FindSeries(parsedEpisodeInfo, tvdbId, tvRageId, imdbId, tmdbId, searchCriteria);

                if (seriesMatch != null)
                {
                    series = seriesMatch.Series;
                    remoteEpisode.SeriesMatchType = seriesMatch.MatchType;
                    remoteEpisode.AmbiguousSeries = seriesMatch.AmbiguousSeries;
                }
            }

            if (series != null)
            {
                remoteEpisode.Series = series;

                // Non-official order doesn't look up episodes by parsed season and absolute number
                if (series.SeasonType != SeasonType.Official)
                {
                    sceneSource = false;
                }

                if (parsedEpisodeInfo.SeasonNumbers.Any() &&
                    ValidateParsedEpisodeInfo.ValidateForSeriesType(parsedEpisodeInfo, series))
                {
                    remoteEpisode.Episodes = GetEpisodes(parsedEpisodeInfo, series, parsedEpisodeInfo.SeasonNumbers.First(), sceneSource, searchCriteria);
                }
            }

            remoteEpisode.Languages = parsedEpisodeInfo.Languages;

            if (remoteEpisode.Episodes == null)
            {
                remoteEpisode.Episodes = new List<Content>();
            }

            if (searchCriteria != null)
            {
                var requestedEpisodes = searchCriteria.Episodes.ToDictionaryIgnoreDuplicates(v => v.Id);
                remoteEpisode.EpisodeRequested = remoteEpisode.Episodes.Any(v => requestedEpisodes.ContainsKey(v.Id));
            }

            return remoteEpisode;
        }

        public List<Content> GetEpisodes(ParsedEpisodeInfo parsedEpisodeInfo, Series series, bool sceneSource, SearchCriteriaBase searchCriteria = null)
        {
            if (sceneSource)
            {
                var remoteEpisode = Map(parsedEpisodeInfo, 0, 0, null, 0, series, searchCriteria);

                return remoteEpisode.Episodes;
            }

            if (parsedEpisodeInfo.SeasonNumbers.Empty())
            {
                return new List<Content>();
            }

            return GetEpisodes(parsedEpisodeInfo, series, parsedEpisodeInfo.SeasonNumbers.First(), sceneSource, searchCriteria);
        }

        private List<Content> GetEpisodes(ParsedEpisodeInfo parsedEpisodeInfo, Series series, int seasonNumber, bool sceneSource, SearchCriteriaBase searchCriteria)
        {
            if (parsedEpisodeInfo.FullSeason)
            {
                if (parsedEpisodeInfo.IsMultiSeason)
                {
                    return GetMultiSeasonEpisodes(parsedEpisodeInfo, series);
                }

                return GetSeasonEpisodes(series, seasonNumber);
            }

            if (parsedEpisodeInfo.IsDaily)
            {
                var episodeInfo = GetDailyEpisode(series, parsedEpisodeInfo.AirDate, parsedEpisodeInfo.DailyPart, searchCriteria);

                if (episodeInfo != null)
                {
                    return new List<Content> { episodeInfo };
                }

                return new List<Content>();
            }

            if (parsedEpisodeInfo.IsAbsoluteNumbering)
            {
                return GetAnimeEpisodes(series, parsedEpisodeInfo, sceneSource);
            }

            if (parsedEpisodeInfo.IsPossibleSceneSeasonSpecial)
            {
                var parsedSpecialEpisodeInfo = ParseSpecialEpisodeTitle(parsedEpisodeInfo, parsedEpisodeInfo.ReleaseTitle, series);

                if (parsedSpecialEpisodeInfo != null)
                {
                    return GetStandardEpisodes(series, parsedSpecialEpisodeInfo, parsedSpecialEpisodeInfo.SeasonNumbers.First(), searchCriteria);
                }
            }

            if (parsedEpisodeInfo.Special && seasonNumber != 0)
            {
                return new List<Content>();
            }

            return GetStandardEpisodes(series, parsedEpisodeInfo, seasonNumber, searchCriteria);
        }

        public ParsedEpisodeInfo ParseSpecialEpisodeTitle(ParsedEpisodeInfo parsedEpisodeInfo, string releaseTitle, int tvdbId, int tvRageId, string imdbId, int tmdbId, SearchCriteriaBase searchCriteria = null)
        {
            if (searchCriteria != null)
            {
                if (tvdbId != 0 && tvdbId == searchCriteria.Series.TvdbId)
                {
                    return ParseSpecialEpisodeTitle(parsedEpisodeInfo, releaseTitle, searchCriteria.Series);
                }

                if (tvRageId != 0 && tvRageId == searchCriteria.Series.TvRageId)
                {
                    return ParseSpecialEpisodeTitle(parsedEpisodeInfo, releaseTitle, searchCriteria.Series);
                }

                if (imdbId.IsNotNullOrWhiteSpace() && imdbId.Equals(searchCriteria.Series.ImdbId, StringComparison.Ordinal))
                {
                    return ParseSpecialEpisodeTitle(parsedEpisodeInfo, releaseTitle, searchCriteria.Series);
                }

                if (tmdbId > 0 && tmdbId == searchCriteria.Series.TmdbId)
                {
                    return ParseSpecialEpisodeTitle(parsedEpisodeInfo, releaseTitle, searchCriteria.Series);
                }
            }

            var series = GetSeries(releaseTitle);

            if (series == null)
            {
                series = _seriesService.FindByTitleInexact(releaseTitle);
            }

            if (series == null && tvdbId > 0)
            {
                series = _seriesService.FindByTvdbId(tvdbId);
            }

            if (series == null && tvRageId > 0)
            {
                series = FindSeriesByTvRageId(tvRageId, parsedEpisodeInfo?.SeriesTitle);
            }

            if (series == null && imdbId.IsNotNullOrWhiteSpace())
            {
                series = FindSeriesByImdbId(imdbId, parsedEpisodeInfo?.SeriesTitle);
            }

            if (series == null && tmdbId > 0)
            {
                series = FindSeriesByTmdbId(tmdbId, parsedEpisodeInfo?.SeriesTitle);
            }

            if (series == null)
            {
                _logger.Debug("No matching series {0}", releaseTitle);
                return null;
            }

            return ParseSpecialEpisodeTitle(parsedEpisodeInfo, releaseTitle, series);
        }

        private List<Content> GetSeasonEpisodes(Series series, int seasonNumber)
        {
            return _episodeService.GetEpisodesBySeason(series.Id, seasonNumber);
        }

        private List<Content> GetMultiSeasonEpisodes(ParsedEpisodeInfo parsedEpisodeInfo, Series series)
        {
            var seriesEpisodes = _episodeService.GetEpisodeBySeries(series.Id);
            var episodes = new List<Content>();

            foreach (var seasonNumber in parsedEpisodeInfo.SeasonNumbers)
            {
                episodes.AddRange(seriesEpisodes.Where(e => e.SeasonNumber == seasonNumber));
            }

            return episodes.DistinctBy(e => e.Id).ToList();
        }

        public ParsedEpisodeInfo ParseSpecialEpisodeTitle(ParsedEpisodeInfo parsedEpisodeInfo, string releaseTitle, Series series)
        {
            // find special episode in series season 0
            var episode = _episodeService.FindEpisodeByTitle(series.Id, 0, releaseTitle);

            if (episode != null)
            {
                // create parsed info from tv episode
                var info = new ParsedEpisodeInfo
                {
                    ReleaseTitle = releaseTitle,
                    SeriesTitle = series.Title,
                    SeriesTitleInfo = new SeriesTitleInfo
                        {
                            Title = series.Title
                        },
                    SeasonNumbers = [episode.SeasonNumber],
                    EpisodeNumbers = new int[1] { episode.EpisodeNumber },
                    FullSeason = false,
                    Quality = QualityParser.ParseQuality(releaseTitle),
                    ReleaseGroup = ReleaseGroupParser.ParseReleaseGroup(releaseTitle),
                    Languages = LanguageParser.ParseLanguages(releaseTitle),
                    Special = true
                };

                _logger.Debug("Found special episode {0} for title '{1}'", info, releaseTitle);
                return info;
            }

            return null;
        }

        private FindSeriesResult FindSeries(ParsedEpisodeInfo parsedEpisodeInfo, int tvdbId, int tvRageId, string imdbId, int tmdbId, SearchCriteriaBase searchCriteria)
        {
            Series series = null;

            if (searchCriteria != null)
            {
                if (searchCriteria.Series.CleanOriginalTitle.IsNotNullOrWhiteSpace() &&
                    searchCriteria.Series.CleanOriginalTitle == parsedEpisodeInfo.SeriesTitle.CleanSeriesTitle())
                {
                    return new FindSeriesResult(searchCriteria.Series, SeriesMatchType.Title);
                }

                if (searchCriteria.Series.CleanTitle == parsedEpisodeInfo.SeriesTitle.CleanSeriesTitle())
                {
                    return new FindSeriesResult(searchCriteria.Series, SeriesMatchType.Title);
                }

                if (tvdbId > 0 && tvdbId == searchCriteria.Series.TvdbId)
                {
                    _logger.ForDebugEvent()
                           .Message("Found matching series by TVDB ID {0}, an alias may be needed for: {1}", tvdbId, parsedEpisodeInfo.SeriesTitle)
                           .Property("TvdbId", tvdbId)
                           .Property("ParsedEpisodeInfo", parsedEpisodeInfo)
                           .WriteSentryWarn("TvdbIdMatch", tvdbId.ToString(), parsedEpisodeInfo.SeriesTitle)
                           .Log();

                    return new FindSeriesResult(searchCriteria.Series, SeriesMatchType.Id);
                }

                if (tvRageId > 0 && tvRageId == searchCriteria.Series.TvRageId && tvdbId <= 0)
                {
                    _logger.ForDebugEvent()
                           .Message("Found matching series by TVRage ID {0}, an alias may be needed for: {1}", tvRageId, parsedEpisodeInfo.SeriesTitle)
                           .Property("TvRageId", tvRageId)
                           .Property("ParsedEpisodeInfo", parsedEpisodeInfo)
                           .WriteSentryWarn("TvRageIdMatch", tvRageId.ToString(), parsedEpisodeInfo.SeriesTitle)
                           .Log();

                    return new FindSeriesResult(searchCriteria.Series, SeriesMatchType.Id);
                }

                if (imdbId.IsNotNullOrWhiteSpace() && imdbId.Equals(searchCriteria.Series.ImdbId, StringComparison.Ordinal) && tvdbId <= 0)
                {
                    _logger.ForDebugEvent()
                           .Message("Found matching series by IMDb ID {0}, an alias may be needed for: {1}", imdbId, parsedEpisodeInfo.SeriesTitle)
                           .Property("ImdbId", imdbId)
                           .Property("ParsedEpisodeInfo", parsedEpisodeInfo)
                           .WriteSentryWarn("ImdbIdMatch", imdbId, parsedEpisodeInfo.SeriesTitle)
                           .Log();

                    return new FindSeriesResult(searchCriteria.Series, SeriesMatchType.Id);
                }

                if (tmdbId > 0 && tmdbId == searchCriteria.Series.TmdbId && tvdbId <= 0)
                {
                    _logger.ForDebugEvent()
                           .Message("Found matching series by TMDb ID {0}, an alias may be needed for: {1}", tmdbId, parsedEpisodeInfo.SeriesTitle)
                           .Property("TmdbId", tmdbId)
                           .Property("ParsedEpisodeInfo", parsedEpisodeInfo)
                           .WriteSentryWarn("TmdbIdMatch", tmdbId.ToString(), parsedEpisodeInfo.SeriesTitle)
                           .Log();

                    return new FindSeriesResult(searchCriteria.Series, SeriesMatchType.Id);
                }
            }

            var ambiguousSeries = new List<Series>();
            var matchType = SeriesMatchType.Unknown;
            series = SelectTitleMatch(_seriesService.FindAllByTitle(parsedEpisodeInfo.SeriesTitle), ambiguousSeries);

            if (series != null)
            {
                matchType = SeriesMatchType.Title;
            }

            if (series == null && parsedEpisodeInfo.SeriesTitleInfo.AllTitles != null)
            {
                series = GetSeriesByAllTitles(parsedEpisodeInfo, ambiguousSeries);
                matchType = SeriesMatchType.Title;
            }

            if (series == null && parsedEpisodeInfo.SeriesTitleInfo.Year > 0)
            {
                series = SelectTitleMatch(_seriesService.FindAllByTitle(parsedEpisodeInfo.SeriesTitleInfo.TitleWithoutYear, parsedEpisodeInfo.SeriesTitleInfo.Year), ambiguousSeries);
                matchType = SeriesMatchType.Title;
            }

            if (series == null && tvdbId > 0)
            {
                series = _seriesService.FindByTvdbId(tvdbId);

                if (series != null)
                {
                    _logger.ForDebugEvent()
                           .Message("Found matching series by TVDB ID {0}, an alias may be needed for: {1}", tvdbId, parsedEpisodeInfo.SeriesTitle)
                           .Property("TvdbId", tvdbId)
                           .Property("ParsedEpisodeInfo", parsedEpisodeInfo)
                           .WriteSentryWarn("TvdbIdMatch", tvdbId.ToString(), parsedEpisodeInfo.SeriesTitle)
                           .Log();

                    matchType = SeriesMatchType.Id;
                }
            }

            if (series == null && tvRageId > 0 && tvdbId <= 0)
            {
                series = FindSeriesByTvRageId(tvRageId, parsedEpisodeInfo?.SeriesTitle, ambiguousSeries);

                if (series != null)
                {
                    _logger.ForDebugEvent()
                           .Message("Found matching series by TVRage ID {0}, an alias may be needed for: {1}", tvRageId, parsedEpisodeInfo.SeriesTitle)
                           .Property("TvRageId", tvRageId)
                           .Property("ParsedEpisodeInfo", parsedEpisodeInfo)
                           .WriteSentryWarn("TvRageIdMatch", tvRageId.ToString(), parsedEpisodeInfo.SeriesTitle)
                           .Log();

                    matchType = SeriesMatchType.Id;
                }
            }

            if (series == null && imdbId.IsNotNullOrWhiteSpace() && tvdbId <= 0)
            {
                series = FindSeriesByImdbId(imdbId, parsedEpisodeInfo?.SeriesTitle, ambiguousSeries);

                if (series != null)
                {
                    _logger.ForDebugEvent()
                           .Message("Found matching series by IMDb ID {0}, an alias may be needed for: {1}", imdbId, parsedEpisodeInfo.SeriesTitle)
                           .Property("ImdbId", imdbId)
                           .Property("ParsedEpisodeInfo", parsedEpisodeInfo)
                           .WriteSentryWarn("ImdbIdMatch", imdbId, parsedEpisodeInfo.SeriesTitle)
                           .Log();

                    matchType = SeriesMatchType.Id;
                }
            }

            if (series == null && tmdbId > 0 && tvdbId <= 0)
            {
                series = FindSeriesByTmdbId(tmdbId, parsedEpisodeInfo?.SeriesTitle, ambiguousSeries);

                if (series != null)
                {
                    _logger.ForDebugEvent()
                           .Message("Found matching series by TMDb ID {0}, an alias may be needed for: {1}", tmdbId, parsedEpisodeInfo.SeriesTitle)
                           .Property("TmdbId", tmdbId)
                           .Property("ParsedEpisodeInfo", parsedEpisodeInfo)
                           .WriteSentryWarn("TmdbIdMatch", tmdbId.ToString(), parsedEpisodeInfo.SeriesTitle)
                           .Log();

                    matchType = SeriesMatchType.Id;
                }
            }

            if (series == null && ambiguousSeries.Any())
            {
                _logger.Debug("Unable to select a series for {0}, matches multiple series: {1}", parsedEpisodeInfo.SeriesTitle, string.Join(", ", ambiguousSeries));
                return new FindSeriesResult(null, SeriesMatchType.Unknown) { AmbiguousSeries = ambiguousSeries };
            }

            if (series == null)
            {
                _logger.Debug("No matching series {0}", parsedEpisodeInfo.SeriesTitle);
                return null;
            }

            return new FindSeriesResult(series, matchType);
        }

        private Series FindSeriesByTvRageId(int tvRageId, string seriesTitle, List<Series> ambiguousSeries = null)
        {
            return SelectSeries(_seriesService.FindByTvRageId(tvRageId), seriesTitle, ambiguousSeries);
        }

        private Series FindSeriesByImdbId(string imdbId, string seriesTitle, List<Series> ambiguousSeries = null)
        {
            return SelectSeries(_seriesService.FindByImdbId(imdbId), seriesTitle, ambiguousSeries);
        }

        private Series FindSeriesByTmdbId(int tmdbId, string seriesTitle, List<Series> ambiguousSeries = null)
        {
            return SelectSeries(_seriesService.FindByTmdbId(tmdbId), seriesTitle, ambiguousSeries);
        }

        private Series SelectSeries(List<Series> matches, string seriesTitle, List<Series> ambiguousSeries)
        {
            if (matches.Count <= 1)
            {
                return matches.FirstOrDefault();
            }

            var cleanTitle = seriesTitle?.CleanSeriesTitle();

            if (cleanTitle.IsNotNullOrWhiteSpace())
            {
                var titleMatches = matches.Where(s => s.CleanTitle == cleanTitle || s.CleanOriginalTitle == cleanTitle).ToList();

                if (titleMatches.Count == 1)
                {
                    return titleMatches.First();
                }
            }

            _logger.Debug("ID matches multiple series ({0}), unable to select one for '{1}'", string.Join(", ", matches), seriesTitle);

            AddAmbiguousSeries(matches, ambiguousSeries);

            return null;
        }

        private static Series SelectTitleMatch(List<Series> titleMatches, List<Series> ambiguousSeries)
        {
            if (titleMatches.Count == 1)
            {
                return titleMatches.First();
            }

            AddAmbiguousSeries(titleMatches, ambiguousSeries);

            return null;
        }

        private static void AddAmbiguousSeries(List<Series> matches, List<Series> ambiguousSeries)
        {
            ambiguousSeries?.AddRange(matches.Where(s => ambiguousSeries.All(a => a.Id != s.Id)));
        }

        private Content GetDailyEpisode(Series series, string airDate, int? part, SearchCriteriaBase searchCriteria)
        {
            Content episodeInfo = null;

            if (searchCriteria != null)
            {
                episodeInfo = searchCriteria.Episodes.SingleOrDefault(
                    e => e.AirDate == airDate);
            }

            if (episodeInfo == null)
            {
                episodeInfo = _episodeService.FindEpisode(series.Id, airDate, part);
            }

            return episodeInfo;
        }

        private List<Content> GetAnimeEpisodes(Series series, ParsedEpisodeInfo parsedEpisodeInfo, bool sceneSource)
        {
            var result = new List<Content>();

            foreach (var absoluteEpisodeNumber in parsedEpisodeInfo.AbsoluteEpisodeNumbers)
            {
                var episodes = new List<Content>();

                if (parsedEpisodeInfo.Special)
                {
                    var episode = _episodeService.FindEpisode(series.Id, 0, absoluteEpisodeNumber);
                    episodes.AddIfNotNull(episode);
                }
                else if (sceneSource && parsedEpisodeInfo.SeasonNumbers.FirstOrDefault() > 1 && parsedEpisodeInfo.EpisodeNumbers.Empty())
                {
                    var episode = _episodeService.FindEpisode(series.Id, parsedEpisodeInfo.SeasonNumbers.First(), absoluteEpisodeNumber);
                    episodes.AddIfNotNull(episode);
                }

                if (episodes.Empty())
                {
                    var episode = _episodeService.FindEpisode(series.Id, absoluteEpisodeNumber);
                    episodes.AddIfNotNull(episode);
                }

                foreach (var episode in episodes)
                {
                    _logger.Debug("Using absolute episode number {0} for: {1} - TVDB: {2}x{3:00}",
                                absoluteEpisodeNumber,
                                series.Title,
                                episode.SeasonNumber,
                                episode.EpisodeNumber);

                    result.Add(episode);
                }
            }

            return result;
        }

        private List<Content> GetStandardEpisodes(Series series, ParsedEpisodeInfo parsedEpisodeInfo, int seasonNumber, SearchCriteriaBase searchCriteria)
        {
            var result = new List<Content>();

            if (parsedEpisodeInfo.EpisodeNumbers == null)
            {
                return new List<Content>();
            }

            foreach (var episodeNumber in parsedEpisodeInfo.EpisodeNumbers)
            {
                Content episodeInfo = null;

                if (searchCriteria != null)
                {
                    episodeInfo = searchCriteria.Episodes.SingleOrDefault(e => e.SeasonNumber == seasonNumber && e.EpisodeNumber == episodeNumber);
                }

                if (episodeInfo == null)
                {
                    episodeInfo = _episodeService.FindEpisode(series.Id, seasonNumber, episodeNumber);
                }

                if (episodeInfo != null)
                {
                    result.Add(episodeInfo);
                }
                else
                {
                    _logger.Debug("Unable to find {0}", parsedEpisodeInfo);
                }
            }

            return result;
        }
    }
}
