using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Platforms;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Parser
{
    public interface IParsingService
    {
        Game GetGame(string title);
        FindGameResult GetGameMatch(string title);
        RemoteContent Map(ParsedContentInfo parsedContentInfo, SearchCriteriaBase searchCriteria = null);
        RemoteContent Map(ParsedContentInfo parsedContentInfo, Game game);
        RemoteContent Map(ParsedContentInfo parsedContentInfo, int gameId, IEnumerable<int> contentIds);
        List<Content> GetContents(ParsedContentInfo parsedContentInfo, Game game, SearchCriteriaBase searchCriteria = null);
        Content FindLibraryContent(string name, PlatformFolder folder);
    }

    public class ParsingService : IParsingService
    {
        private static readonly Regex YearRegex = new(@"^(?<title>.*\S)[\s(\[]+(?<year>(?:19|20)\d{2})[)\]]?$", RegexOptions.Compiled);

        private readonly IContentService _contentService;
        private readonly IGameService _gameService;
        private readonly IPlatformService _platformService;
        private readonly Logger _logger;

        public ParsingService(IContentService contentService,
                              IGameService gameService,
                              IPlatformService platformService,
                              Logger logger)
        {
            _contentService = contentService;
            _gameService = gameService;
            _platformService = platformService;
            _logger = logger;
        }

        public Game GetGame(string title)
        {
            return GetGameMatch(title).Game;
        }

        public FindGameResult GetGameMatch(string title)
        {
            var parsedContentInfo = GameReleaseParser.Parse(title);

            return parsedContentInfo == null
                ? new FindGameResult(null, GameMatchType.Unknown)
                : FindGame(parsedContentInfo, FindPlatform(parsedContentInfo), null);
        }

        public RemoteContent Map(ParsedContentInfo parsedContentInfo, SearchCriteriaBase searchCriteria = null)
        {
            var platform = FindPlatform(parsedContentInfo);
            var gameMatch = FindGame(parsedContentInfo, platform, searchCriteria);
            var remoteContent = Map(parsedContentInfo, gameMatch.Game, platform, searchCriteria);

            remoteContent.GameMatchType = gameMatch.MatchType;
            remoteContent.AmbiguousGames = gameMatch.AmbiguousGames;

            return remoteContent;
        }

        public RemoteContent Map(ParsedContentInfo parsedContentInfo, Game game)
        {
            return Map(parsedContentInfo, game, FindPlatform(parsedContentInfo), null);
        }

        public RemoteContent Map(ParsedContentInfo parsedContentInfo, int gameId, IEnumerable<int> contentIds)
        {
            var contents = _contentService.GetContents(contentIds);

            return new RemoteContent
                   {
                       ParsedContentInfo = parsedContentInfo,
                       Game = _gameService.GetGame(gameId),
                       Platform = contents.Any() ? _platformService.GetById(contents.First().PlatformId) : FindPlatform(parsedContentInfo),
                       Contents = contents
                   };
        }

        public List<Content> GetContents(ParsedContentInfo parsedContentInfo, Game game, SearchCriteriaBase searchCriteria = null)
        {
            return GetContents(parsedContentInfo, game, FindPlatform(parsedContentInfo), searchCriteria);
        }

        // For what is already in the folder of a Platform: a link gives the right to delete the element, so both
        // the main title and the year must designate one Game, and nothing is guessed. Null in any doubt.
        public Content FindLibraryContent(string name, PlatformFolder folder)
        {
            var parsedContentInfo = GameReleaseParser.Parse(name);

            if (parsedContentInfo?.GameTitle == null ||
                parsedContentInfo.HasMultipleGames ||
                parsedContentInfo.IsRecomp ||
                !parsedContentInfo.Contents.Contains(ContentType.BaseGame) ||
                (parsedContentInfo.PlatformKey != null && parsedContentInfo.PlatformKey != folder.PlatformKey))
            {
                return null;
            }

            var match = YearRegex.Match(parsedContentInfo.GameTitle);

            if (!match.Success)
            {
                return null;
            }

            var year = int.Parse(match.Groups["year"].Value);
            var games = _gameService.FindAllByTitle(match.Groups["title"].Value)
                .Where(g => g.Year == year && g.Ports.Any(p => p.PlatformId == folder.PlatformId))
                .ToList();

            if (games.Count != 1)
            {
                return null;
            }

            var content = _contentService.FindContent(games.Single().Id, folder.PlatformId, Content.BaseGameNumber);

            if (content == null || content.HasFile)
            {
                return null;
            }

            content.Game = games.Single();

            return content;
        }

        private RemoteContent Map(ParsedContentInfo parsedContentInfo, Game game, Platform platform, SearchCriteriaBase searchCriteria)
        {
            var remoteContent = new RemoteContent
            {
                ParsedContentInfo = parsedContentInfo,
                Game = game,
                Platform = platform,
                Languages = parsedContentInfo.Criteria.Languages
            };

            if (game != null)
            {
                remoteContent.Contents = GetContents(parsedContentInfo, game, platform, searchCriteria);
            }

            if (searchCriteria != null)
            {
                var requestedContents = searchCriteria.Contents.ToDictionaryIgnoreDuplicates(v => v.Id);
                remoteContent.ContentRequested = remoteContent.Contents.Any(v => requestedContents.ContainsKey(v.Id));
            }

            return remoteContent;
        }

        private Platform FindPlatform(ParsedContentInfo parsedContentInfo)
        {
            return parsedContentInfo.PlatformKey == null ? null : _platformService.FindByKey(parsedContentInfo.PlatformKey);
        }

        // In v1, a release is attached to the base game of its Port, even when it also holds an update or a DLC
        private List<Content> GetContents(ParsedContentInfo parsedContentInfo, Game game, Platform platform, SearchCriteriaBase searchCriteria)
        {
            if (platform == null ||
                parsedContentInfo.HasMultipleGames ||
                parsedContentInfo.IsRecomp ||
                !parsedContentInfo.Contents.Contains(ContentType.BaseGame))
            {
                return new List<Content>();
            }

            var content = searchCriteria?.Contents.SingleOrDefault(c => c.GameId == game.Id && c.PlatformId == platform.Id && c.ContentNumber == Content.BaseGameNumber) ??
                          _contentService.FindContent(game.Id, platform.Id, Content.BaseGameNumber);

            if (content == null)
            {
                _logger.Debug("{0} has no port on {1}", game, platform.Name);
                return new List<Content>();
            }

            return new List<Content> { content };
        }

        private FindGameResult FindGame(ParsedContentInfo parsedContentInfo, Platform platform, SearchCriteriaBase searchCriteria)
        {
            var title = parsedContentInfo.GameTitle;
            var searchedGame = searchCriteria?.Game;

            if (searchedGame != null && HasTitle(searchedGame, title) && (platform == null || HasPort(searchedGame, platform)))
            {
                return new FindGameResult(searchedGame, GameMatchType.Title);
            }

            var matchType = GameMatchType.Title;
            var games = FindAllByTitleOrYear(title, FindAllByTitleOrVariant);

            // The main title of a Game always wins: IGDB gives "Final Fantasy VII: Advent Children",
            // a film, as another title of an unlicensed copy of Final Fantasy VII
            if (games.Empty())
            {
                matchType = GameMatchType.Alias;
                games = FindAllByTitleOrYear(title, _gameService.FindAllByAlternativeTitle);
            }

            if (games.Count > 1 && platform != null)
            {
                var gamesWithPort = games.Where(g => HasPort(g, platform)).ToList();

                if (gamesWithPort.Any())
                {
                    games = gamesWithPort;
                }
            }

            if (games.Count > 1 && searchedGame != null)
            {
                var searchedGames = games.Where(g => g.Id == searchedGame.Id).ToList();

                if (searchedGames.Any())
                {
                    games = searchedGames;
                }
            }

            if (games.Count > 1)
            {
                _logger.Debug("Unable to select a game for {0}, matches multiple games: {1}", title, string.Join(", ", games));
                return new FindGameResult(null, GameMatchType.Unknown) { AmbiguousGames = games };
            }

            if (games.Empty())
            {
                _logger.Debug("No matching game {0}", title);
                return new FindGameResult(null, GameMatchType.Unknown);
            }

            return new FindGameResult(games.Single(), matchType);
        }

        // The year can belong to the title (Cinema Simulator 2027) or tell two Games apart (Doom 2016)
        private static List<Game> FindAllByTitleOrYear(string title, Func<string, List<Game>> findAll)
        {
            var games = findAll(title);

            if (games.Any())
            {
                return games;
            }

            var match = YearRegex.Match(title);

            if (!match.Success)
            {
                match = YearRegex.Match(GameVariant.Remove(title));
            }

            if (!match.Success)
            {
                return games;
            }

            var year = int.Parse(match.Groups["year"].Value);

            return findAll(match.Groups["title"].Value).Where(g => g.Year == year).ToList();
        }

        private List<Game> FindAllByTitleOrVariant(string title)
        {
            var games = _gameService.FindAllByTitle(title);

            return games.Any() ? games : _gameService.FindAllByTitleWithoutVariant(title);
        }

        private static bool HasTitle(Game game, string title)
        {
            return game.CleanTitle == title.CleanGameTitle();
        }

        private static bool HasPort(Game game, Platform platform)
        {
            return game.Ports.Any(p => p.PlatformId == platform.Id);
        }
    }
}
