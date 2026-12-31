using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Exceptions;
using NzbDrone.Core.MetadataSource.Igdb.Resource;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Platforms;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.MetadataSource.Igdb;

public class IgdbGameProvider : IProvideGameInfo, ISearchForNewGame
{
    // Measured on Chrono Trigger: three levels, ports of ports included
    private const int MaxLevels = 5;
    private const int SearchLimit = 50;

    // The most IGDB returns at once
    private const int EntryLimit = 500;

    // IGDB adds the id of every expanded record (platforms.slug also gives platforms.id)
    private const string Fields =
        "fields name,alternative_names.name,alternative_names.comment,game_localizations.name,slug,summary,first_release_date,total_rating,total_rating_count,parent_game,version_parent," +
        "game_type.type,game_status.status,cover.image_id,artworks.image_id,genres.name," +
        "involved_companies.publisher,involved_companies.company.name,platforms.slug," +
        "release_dates.date,release_dates.platform,release_dates.date_format.format,release_dates.status.name;";

    private const string IdentifierPrefix = "igdb:";

    private readonly IIgdbProxy _proxy;
    private readonly IPlatformService _platformService;
    private readonly IGameService _gameService;
    private readonly Logger _logger;

    public IgdbGameProvider(IIgdbProxy proxy, IPlatformService platformService, IGameService gameService, Logger logger)
    {
        _proxy = proxy;
        _platformService = platformService;
        _gameService = gameService;
        _logger = logger;
    }

    public Tuple<Game, List<Content>> GetGameInfo(int igdbId)
    {
        var root = GetEntries($"id = ({igdbId})").SingleOrDefault();

        if (root == null)
        {
            throw new GameNotFoundException(igdbId, $"IGDB has no entry {igdbId}, it was removed or merged with another one.");
        }

        if (!IsGame(root))
        {
            throw new GameNotFoundException(igdbId, $"The IGDB entry {igdbId} is not or no longer a Game, but a port, an edition, a DLC or a mod of one.");
        }

        var (ports, dlc) = GetDescendants(root);
        var baseGames = GroupByPlatform([root, .. ports]);
        var dlcByPlatform = GroupByPlatform(dlc).ToDictionary(g => g.Platform.Id, g => g.Entries);
        var contents = new List<Content>();

        foreach (var (platform, entries) in baseGames)
        {
            contents.Add(IgdbGameMapper.MapBaseGame(platform, entries));
            contents.AddRange(dlcByPlatform.GetValueOrDefault(platform.Id, []).Select(e => IgdbGameMapper.MapDlc(platform, e)));
        }

        return Tuple.Create(IgdbGameMapper.MapGame(root, baseGames.Select(g => g.Platform)), contents);
    }

    public List<Game> SearchForNewGame(string title)
    {
        if (title.IsNullOrWhiteSpace())
        {
            return [];
        }

        title = title.Trim();

        if (title.StartsWith(IdentifierPrefix, StringComparison.OrdinalIgnoreCase))
        {
            return SearchByIdentifier(title[IdentifierPrefix.Length..]);
        }

        int[] types = [.. IgdbGameTypes.Games, .. IgdbGameTypes.Ports];
        var query = $"{Fields} search \"{Escape(title)}\"; where game_type = ({string.Join(",", types)}); limit {SearchLimit};";
        var results = _proxy.GetGames(query).Where(e => e.VersionParent == null).ToList();
        var known = GetWithAncestors(results);
        var cleanTitle = title.CleanGameTitle();

        // A port stands for its Game, which comes out once
        return known.Values
            .Select(e => (Entry: e, Root: FindGame(e, known)))
            .Where(e => e.Root != null)
            .GroupBy(e => e.Root.Id)
            .Select(g => (g.First().Root, Entries: g.Select(e => e.Entry).ToList()))
            .OrderByDescending(g => g.Entries.Any(e => e.Name.CleanGameTitle() == cleanTitle))
            .ThenByDescending(g => g.Root.TotalRatingCount)
            .Select(g => IgdbGameMapper.MapGame(g.Root, GroupByPlatform(g.Entries).Select(p => p.Platform)))
            .Where(g => g.Ports.Any())
            .Select(g => _gameService.FindByIgdbId(g.IgdbId) ?? g)
            .ToList();
    }

    private List<Game> SearchByIdentifier(string identifier)
    {
        if (!int.TryParse(identifier, out var igdbId) || igdbId <= 0)
        {
            return [];
        }

        try
        {
            var game = _gameService.FindByIgdbId(igdbId) ?? GetGameInfo(igdbId).Item1;

            return game.Ports.Any() ? [game] : [];
        }
        catch (GameNotFoundException e)
        {
            _logger.Debug(e.Message);

            return [];
        }
    }

    private static bool IsGame(IgdbGameResource entry)
    {
        return IgdbGameTypes.Games.Contains(entry.GameType.Id) && entry.VersionParent == null;
    }

    private static bool IsPort(IgdbGameResource entry)
    {
        return IgdbGameTypes.Ports.Contains(entry.GameType.Id);
    }

    private static string Escape(string title)
    {
        return title.Replace("\\", "\\\\").Replace("\"", "\\\"");
    }

    private List<IgdbGameResource> GetEntries(string condition)
    {
        var entries = _proxy.GetGames($"{Fields} where {condition}; limit {EntryLimit};");

        if (entries.Count == EntryLimit)
        {
            _logger.Warn("IGDB returned its maximum of {0} entries, some may be missing for: {1}", EntryLimit, condition);
        }

        return entries;
    }

    // Keeps the order of the results, then adds the entries needed to climb from each port to its Game.
    private Dictionary<int, IgdbGameResource> GetWithAncestors(List<IgdbGameResource> results)
    {
        var known = new Dictionary<int, IgdbGameResource>();
        var requested = new HashSet<int>();

        results.ForEach(e => known[e.Id] = e);

        for (var level = 0; level < MaxLevels; level++)
        {
            var missing = known.Values
                .Where(e => IsPort(e) && e.ParentGame.HasValue && !known.ContainsKey(e.ParentGame.Value))
                .Select(e => e.ParentGame.Value)
                .Where(requested.Add)
                .ToList();

            if (missing.Empty())
            {
                break;
            }

            GetEntries($"id = ({string.Join(",", missing)})").ForEach(e => known[e.Id] = e);
        }

        return known;
    }

    private static IgdbGameResource FindGame(IgdbGameResource entry, Dictionary<int, IgdbGameResource> known)
    {
        var visited = new HashSet<int>();

        while (entry != null && IsPort(entry) && visited.Add(entry.Id))
        {
            entry = entry.ParentGame.HasValue ? known.GetValueOrDefault(entry.ParentGame.Value) : null;
        }

        return entry != null && IsGame(entry) ? entry : null;
    }

    private (List<IgdbGameResource> Ports, List<IgdbGameResource> Dlc) GetDescendants(IgdbGameResource root)
    {
        var ports = new List<IgdbGameResource>();
        var dlc = new List<IgdbGameResource>();
        var seen = new HashSet<int> { root.Id };
        var portIds = new HashSet<int> { root.Id }; // the Game itself counts as one
        var parents = new List<int> { root.Id };
        int[] types = [.. IgdbGameTypes.Ports, .. IgdbGameTypes.Contents];

        for (var level = 0; level < MaxLevels && parents.Any(); level++)
        {
            var children = GetEntries($"parent_game = ({string.Join(",", parents)}) & game_type = ({string.Join(",", types)})")
                .Where(e => e.VersionParent == null)
                .OrderBy(e => e.Id)
                .ToList();

            parents.Clear();

            foreach (var child in children)
            {
                var isPort = IsPort(child);

                // The port of a DLC does not make the Game available on its Platform
                if ((isPort && !portIds.Contains(child.ParentGame.Value)) || !seen.Add(child.Id))
                {
                    continue;
                }

                if (isPort)
                {
                    portIds.Add(child.Id);
                }

                (isPort ? ports : dlc).Add(child);
                parents.Add(child.Id);
            }
        }

        if (parents.Any())
        {
            _logger.Warn("Stopped reading the descendants of {0} on IGDB after {1} levels", root.Name, MaxLevels);
        }

        return (ports, dlc);
    }

    // Several IGDB platforms can be the same Platform (SNES and Super Famicom)
    private List<(Platform Platform, List<IgdbGameResource> Entries)> GroupByPlatform(IEnumerable<IgdbGameResource> entries)
    {
        return entries
            .SelectMany(e => e.Platforms.Select(p => (Platform: FindSupportedPlatform(p.Id), Entry: e)))
            .Where(e => e.Platform != null)
            .GroupBy(e => e.Platform.Id)
            .OrderBy(g => g.Key)
            .Select(g => (g.First().Platform, g.Select(e => e.Entry).Distinct().ToList()))
            .ToList();
    }

    private Platform FindSupportedPlatform(int igdbId)
    {
        var platform = _platformService.FindByIgdbId(igdbId);

        return PlatformCatalog.All.Any(d => d.IsSupported && d.Key == platform?.Key) ? platform : null;
    }
}
