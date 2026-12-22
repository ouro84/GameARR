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
        Game GetGame(string title);
        FindGameResult GetGameMatch(string title);
        RemoteContent Map(ParsedContentInfo parsedContentInfo, int tvdbId, int tvRageId, string imdbId, int tmdbId, SearchCriteriaBase searchCriteria = null);
        RemoteContent Map(ParsedContentInfo parsedContentInfo, Game game);
        RemoteContent Map(ParsedContentInfo parsedContentInfo, int gameId, IEnumerable<int> contentIds);
        List<Content> GetContents(ParsedContentInfo parsedContentInfo, Game game, bool sceneSource, SearchCriteriaBase searchCriteria = null);
    }

    public class ParsingService : IParsingService
    {
        private readonly IContentService _contentService;
        private readonly IGameService _gameService;
        private readonly Logger _logger;

        public ParsingService(IContentService contentService,
                              IGameService gameService,
                              Logger logger)
        {
            _contentService = contentService;
            _gameService = gameService;
            _logger = logger;
        }

        public Game GetGame(string title)
        {
            return GetGameMatch(title).Game;
        }

        public FindGameResult GetGameMatch(string title)
        {
            var ambiguousGames = new List<Game>();
            var result = FindGameByTitle(title, ambiguousGames);

            if (result.Game == null && ambiguousGames.Any())
            {
                _logger.Debug("Title {0} matches multiple games: {1}", title, string.Join(", ", ambiguousGames));
                result.AmbiguousGames = ambiguousGames;
            }

            return result;
        }

        private FindGameResult FindGameByTitle(string title, List<Game> ambiguousGames)
        {
            var parsedContentInfo = Parser.ParseTitle(title);

            if (parsedContentInfo == null)
            {
                return CreateResult(SelectTitleMatch(_gameService.FindAllByTitle(title), ambiguousGames), GameMatchType.Title);
            }

            var game = SelectTitleMatch(_gameService.FindAllByTitle(parsedContentInfo.GameTitle), ambiguousGames);

            if (game == null && parsedContentInfo.GameTitleInfo.AllTitles != null)
            {
                game = GetGameByAllTitles(parsedContentInfo, ambiguousGames);
            }

            if (game == null)
            {
                game = SelectTitleMatch(_gameService.FindAllByTitle(parsedContentInfo.GameTitleInfo.TitleWithoutYear, parsedContentInfo.GameTitleInfo.Year), ambiguousGames);
            }

            return CreateResult(game, GameMatchType.Title);
        }

        private static FindGameResult CreateResult(Game game, GameMatchType matchType)
        {
            return new FindGameResult(game, game == null ? GameMatchType.Unknown : matchType);
        }

        private Game GetGameByAllTitles(ParsedContentInfo parsedContentInfo, List<Game> ambiguousGames)
        {
            var year = parsedContentInfo.GameTitleInfo.Year;
            Game foundGame = null;

            // Match each title individually, they must all resolve to the same tvdbid
            foreach (var title in parsedContentInfo.GameTitleInfo.AllTitles)
            {
                Game game = null;

                if (year > 0)
                {
                    game = SelectTitleMatch(_gameService.FindAllByTitle(title, year), ambiguousGames);

                    // Fall back to title + year being part of the title, this will allow
                    // matching games with the same name that include the year in the title.
                    if (game == null)
                    {
                        game = SelectTitleMatch(_gameService.FindAllByTitle($"{title} {year}"), ambiguousGames);
                    }
                }
                else
                {
                    game = SelectTitleMatch(_gameService.FindAllByTitle(title), ambiguousGames);
                }

                if (game == null)
                {
                    _logger.Trace("Title {0} not matching any game.", title);
                    continue;
                }

                if (foundGame != null && game.TvdbId != foundGame.TvdbId)
                {
                    _logger.Trace("Title {0} both matches tvdbid {1} and {2}, no game selected.", parsedContentInfo.GameTitle, foundGame.TvdbId, game.TvdbId);
                    return null;
                }

                foundGame ??= game;
            }

            return foundGame;
        }

        public RemoteContent Map(ParsedContentInfo parsedContentInfo, int tvdbId, int tvRageId, string imdbId, int tmdbId, SearchCriteriaBase searchCriteria = null)
        {
            return Map(parsedContentInfo, tvdbId, tvRageId, imdbId, tmdbId, null, searchCriteria);
        }

        public RemoteContent Map(ParsedContentInfo parsedContentInfo, Game game)
        {
            return Map(parsedContentInfo, 0, 0, null, 0, game, null);
        }

        public RemoteContent Map(ParsedContentInfo parsedContentInfo, int gameId, IEnumerable<int> contentIds)
        {
            return new RemoteContent
                   {
                       ParsedContentInfo = parsedContentInfo,
                       Game = _gameService.GetGame(gameId),
                       Contents = _contentService.GetContents(contentIds)
                   };
        }

        private RemoteContent Map(ParsedContentInfo parsedContentInfo, int tvdbId, int tvRageId, string imdbId, int tmdbId, Game game, SearchCriteriaBase searchCriteria)
        {
            var remoteContent = new RemoteContent
            {
                ParsedContentInfo = parsedContentInfo
            };

            if (game == null)
            {
                var gameMatch = FindGame(parsedContentInfo, tvdbId, tvRageId, imdbId, tmdbId, searchCriteria);

                if (gameMatch != null)
                {
                    game = gameMatch.Game;
                    remoteContent.GameMatchType = gameMatch.MatchType;
                    remoteContent.AmbiguousGames = gameMatch.AmbiguousGames;
                }
            }

            if (game != null)
            {
                remoteContent.Game = game;

                if (parsedContentInfo.PlatformIds.Any())
                {
                    remoteContent.Contents = GetContents(parsedContentInfo, game, parsedContentInfo.PlatformIds.First(), searchCriteria);
                }
            }

            remoteContent.Languages = parsedContentInfo.Languages;

            if (remoteContent.Contents == null)
            {
                remoteContent.Contents = new List<Content>();
            }

            if (searchCriteria != null)
            {
                var requestedContents = searchCriteria.Episodes.ToDictionaryIgnoreDuplicates(v => v.Id);
                remoteContent.ContentRequested = remoteContent.Contents.Any(v => requestedContents.ContainsKey(v.Id));
            }

            return remoteContent;
        }

        public List<Content> GetContents(ParsedContentInfo parsedContentInfo, Game game, bool sceneSource, SearchCriteriaBase searchCriteria = null)
        {
            if (sceneSource)
            {
                var remoteContent = Map(parsedContentInfo, 0, 0, null, 0, game, searchCriteria);

                return remoteContent.Contents;
            }

            if (parsedContentInfo.PlatformIds.Empty())
            {
                return new List<Content>();
            }

            return GetContents(parsedContentInfo, game, parsedContentInfo.PlatformIds.First(), searchCriteria);
        }

        private List<Content> GetContents(ParsedContentInfo parsedContentInfo, Game game, int platformId, SearchCriteriaBase searchCriteria)
        {
            if (parsedContentInfo.FullPort)
            {
                if (parsedContentInfo.IsMultiPort)
                {
                    return GetMultiPortContents(parsedContentInfo, game);
                }

                return GetPortContents(game, platformId);
            }

            return GetStandardContents(game, parsedContentInfo, platformId, searchCriteria);
        }

        private List<Content> GetPortContents(Game game, int platformId)
        {
            return _contentService.GetContentsByPort(game.Id, platformId);
        }

        private List<Content> GetMultiPortContents(ParsedContentInfo parsedContentInfo, Game game)
        {
            var gameContents = _contentService.GetContentByGame(game.Id);
            var contents = new List<Content>();

            foreach (var platformId in parsedContentInfo.PlatformIds)
            {
                contents.AddRange(gameContents.Where(e => e.PlatformId == platformId));
            }

            return contents.DistinctBy(e => e.Id).ToList();
        }

        private FindGameResult FindGame(ParsedContentInfo parsedContentInfo, int tvdbId, int tvRageId, string imdbId, int tmdbId, SearchCriteriaBase searchCriteria)
        {
            Game game = null;

            if (searchCriteria != null)
            {
                if (searchCriteria.Series.CleanOriginalTitle.IsNotNullOrWhiteSpace() &&
                    searchCriteria.Series.CleanOriginalTitle == parsedContentInfo.GameTitle.CleanSeriesTitle())
                {
                    return new FindGameResult(searchCriteria.Series, GameMatchType.Title);
                }

                if (searchCriteria.Series.CleanTitle == parsedContentInfo.GameTitle.CleanSeriesTitle())
                {
                    return new FindGameResult(searchCriteria.Series, GameMatchType.Title);
                }

                if (tvdbId > 0 && tvdbId == searchCriteria.Series.TvdbId)
                {
                    _logger.ForDebugEvent()
                           .Message("Found matching game by TVDB ID {0}, an alias may be needed for: {1}", tvdbId, parsedContentInfo.GameTitle)
                           .Property("TvdbId", tvdbId)
                           .Property("ParsedContentInfo", parsedContentInfo)
                           .WriteSentryWarn("TvdbIdMatch", tvdbId.ToString(), parsedContentInfo.GameTitle)
                           .Log();

                    return new FindGameResult(searchCriteria.Series, GameMatchType.Id);
                }

                if (tvRageId > 0 && tvRageId == searchCriteria.Series.TvRageId && tvdbId <= 0)
                {
                    _logger.ForDebugEvent()
                           .Message("Found matching game by TVRage ID {0}, an alias may be needed for: {1}", tvRageId, parsedContentInfo.GameTitle)
                           .Property("TvRageId", tvRageId)
                           .Property("ParsedContentInfo", parsedContentInfo)
                           .WriteSentryWarn("TvRageIdMatch", tvRageId.ToString(), parsedContentInfo.GameTitle)
                           .Log();

                    return new FindGameResult(searchCriteria.Series, GameMatchType.Id);
                }

                if (imdbId.IsNotNullOrWhiteSpace() && imdbId.Equals(searchCriteria.Series.ImdbId, StringComparison.Ordinal) && tvdbId <= 0)
                {
                    _logger.ForDebugEvent()
                           .Message("Found matching game by IMDb ID {0}, an alias may be needed for: {1}", imdbId, parsedContentInfo.GameTitle)
                           .Property("ImdbId", imdbId)
                           .Property("ParsedContentInfo", parsedContentInfo)
                           .WriteSentryWarn("ImdbIdMatch", imdbId, parsedContentInfo.GameTitle)
                           .Log();

                    return new FindGameResult(searchCriteria.Series, GameMatchType.Id);
                }

                if (tmdbId > 0 && tmdbId == searchCriteria.Series.TmdbId && tvdbId <= 0)
                {
                    _logger.ForDebugEvent()
                           .Message("Found matching game by TMDb ID {0}, an alias may be needed for: {1}", tmdbId, parsedContentInfo.GameTitle)
                           .Property("TmdbId", tmdbId)
                           .Property("ParsedContentInfo", parsedContentInfo)
                           .WriteSentryWarn("TmdbIdMatch", tmdbId.ToString(), parsedContentInfo.GameTitle)
                           .Log();

                    return new FindGameResult(searchCriteria.Series, GameMatchType.Id);
                }
            }

            var ambiguousGames = new List<Game>();
            var matchType = GameMatchType.Unknown;
            game = SelectTitleMatch(_gameService.FindAllByTitle(parsedContentInfo.GameTitle), ambiguousGames);

            if (game != null)
            {
                matchType = GameMatchType.Title;
            }

            if (game == null && parsedContentInfo.GameTitleInfo.AllTitles != null)
            {
                game = GetGameByAllTitles(parsedContentInfo, ambiguousGames);
                matchType = GameMatchType.Title;
            }

            if (game == null && parsedContentInfo.GameTitleInfo.Year > 0)
            {
                game = SelectTitleMatch(_gameService.FindAllByTitle(parsedContentInfo.GameTitleInfo.TitleWithoutYear, parsedContentInfo.GameTitleInfo.Year), ambiguousGames);
                matchType = GameMatchType.Title;
            }

            if (game == null && tvdbId > 0)
            {
                game = _gameService.FindByTvdbId(tvdbId);

                if (game != null)
                {
                    _logger.ForDebugEvent()
                           .Message("Found matching game by TVDB ID {0}, an alias may be needed for: {1}", tvdbId, parsedContentInfo.GameTitle)
                           .Property("TvdbId", tvdbId)
                           .Property("ParsedContentInfo", parsedContentInfo)
                           .WriteSentryWarn("TvdbIdMatch", tvdbId.ToString(), parsedContentInfo.GameTitle)
                           .Log();

                    matchType = GameMatchType.Id;
                }
            }

            if (game == null && tvRageId > 0 && tvdbId <= 0)
            {
                game = FindGameByTvRageId(tvRageId, parsedContentInfo?.GameTitle, ambiguousGames);

                if (game != null)
                {
                    _logger.ForDebugEvent()
                           .Message("Found matching game by TVRage ID {0}, an alias may be needed for: {1}", tvRageId, parsedContentInfo.GameTitle)
                           .Property("TvRageId", tvRageId)
                           .Property("ParsedContentInfo", parsedContentInfo)
                           .WriteSentryWarn("TvRageIdMatch", tvRageId.ToString(), parsedContentInfo.GameTitle)
                           .Log();

                    matchType = GameMatchType.Id;
                }
            }

            if (game == null && imdbId.IsNotNullOrWhiteSpace() && tvdbId <= 0)
            {
                game = FindGameByImdbId(imdbId, parsedContentInfo?.GameTitle, ambiguousGames);

                if (game != null)
                {
                    _logger.ForDebugEvent()
                           .Message("Found matching game by IMDb ID {0}, an alias may be needed for: {1}", imdbId, parsedContentInfo.GameTitle)
                           .Property("ImdbId", imdbId)
                           .Property("ParsedContentInfo", parsedContentInfo)
                           .WriteSentryWarn("ImdbIdMatch", imdbId, parsedContentInfo.GameTitle)
                           .Log();

                    matchType = GameMatchType.Id;
                }
            }

            if (game == null && tmdbId > 0 && tvdbId <= 0)
            {
                game = FindGameByTmdbId(tmdbId, parsedContentInfo?.GameTitle, ambiguousGames);

                if (game != null)
                {
                    _logger.ForDebugEvent()
                           .Message("Found matching game by TMDb ID {0}, an alias may be needed for: {1}", tmdbId, parsedContentInfo.GameTitle)
                           .Property("TmdbId", tmdbId)
                           .Property("ParsedContentInfo", parsedContentInfo)
                           .WriteSentryWarn("TmdbIdMatch", tmdbId.ToString(), parsedContentInfo.GameTitle)
                           .Log();

                    matchType = GameMatchType.Id;
                }
            }

            if (game == null && ambiguousGames.Any())
            {
                _logger.Debug("Unable to select a game for {0}, matches multiple games: {1}", parsedContentInfo.GameTitle, string.Join(", ", ambiguousGames));
                return new FindGameResult(null, GameMatchType.Unknown) { AmbiguousGames = ambiguousGames };
            }

            if (game == null)
            {
                _logger.Debug("No matching game {0}", parsedContentInfo.GameTitle);
                return null;
            }

            return new FindGameResult(game, matchType);
        }

        private Game FindGameByTvRageId(int tvRageId, string gameTitle, List<Game> ambiguousGames = null)
        {
            return SelectGame(_gameService.FindByTvRageId(tvRageId), gameTitle, ambiguousGames);
        }

        private Game FindGameByImdbId(string imdbId, string gameTitle, List<Game> ambiguousGames = null)
        {
            return SelectGame(_gameService.FindByImdbId(imdbId), gameTitle, ambiguousGames);
        }

        private Game FindGameByTmdbId(int tmdbId, string gameTitle, List<Game> ambiguousGames = null)
        {
            return SelectGame(_gameService.FindByTmdbId(tmdbId), gameTitle, ambiguousGames);
        }

        private Game SelectGame(List<Game> matches, string gameTitle, List<Game> ambiguousGames)
        {
            if (matches.Count <= 1)
            {
                return matches.FirstOrDefault();
            }

            var cleanTitle = gameTitle?.CleanSeriesTitle();

            if (cleanTitle.IsNotNullOrWhiteSpace())
            {
                var titleMatches = matches.Where(s => s.CleanTitle == cleanTitle || s.CleanOriginalTitle == cleanTitle).ToList();

                if (titleMatches.Count == 1)
                {
                    return titleMatches.First();
                }
            }

            _logger.Debug("ID matches multiple games ({0}), unable to select one for '{1}'", string.Join(", ", matches), gameTitle);

            AddAmbiguousGames(matches, ambiguousGames);

            return null;
        }

        private static Game SelectTitleMatch(List<Game> titleMatches, List<Game> ambiguousGames)
        {
            if (titleMatches.Count == 1)
            {
                return titleMatches.First();
            }

            AddAmbiguousGames(titleMatches, ambiguousGames);

            return null;
        }

        private static void AddAmbiguousGames(List<Game> matches, List<Game> ambiguousGames)
        {
            ambiguousGames?.AddRange(matches.Where(s => ambiguousGames.All(a => a.Id != s.Id)));
        }

        private List<Content> GetStandardContents(Game game, ParsedContentInfo parsedContentInfo, int platformId, SearchCriteriaBase searchCriteria)
        {
            var result = new List<Content>();

            if (parsedContentInfo.ContentNumbers == null)
            {
                return new List<Content>();
            }

            foreach (var contentNumber in parsedContentInfo.ContentNumbers)
            {
                Content contentInfo = null;

                if (searchCriteria != null)
                {
                    contentInfo = searchCriteria.Episodes.SingleOrDefault(e => e.PlatformId == platformId && e.ContentNumber == contentNumber);
                }

                if (contentInfo == null)
                {
                    contentInfo = _contentService.FindContent(game.Id, platformId, contentNumber);
                }

                if (contentInfo != null)
                {
                    result.Add(contentInfo);
                }
                else
                {
                    _logger.Debug("Unable to find {0}", parsedContentInfo);
                }
            }

            return result;
        }
    }
}
