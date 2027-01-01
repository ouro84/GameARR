using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Platforms;

namespace NzbDrone.Core.Parser;

// Reads a release name in three parts: the leading labels ([SWITCH].[PACK]), the title of
// the Game, then the details, which start at the first marker found by DetailsRegex.
public static class GameReleaseParser
{
    // Newznab: PC/Mac. An indexer may give its parent too, so it is read first. No category names Linux.
    private const int MacCategory = 4030;

    // Newznab: PC, then PC/Games, which no title of the sample uses
    private static readonly int[] PcCategories = [4000, 4050];

    private static readonly Regex LeadingLabelsRegex = new(@"^(?:[\s.]*\[(?<label>[^\[\]]+)\])+[\s.]*", RegexOptions.Compiled);

    private static readonly Regex DetailsRegex = new(@"\[
            |\((?=\s*(?:v\.?\s?\d|v\.?build|build[\s._]?\d|update|incl?[\s._]|\+|multi\d*\)|[a-z]{4}\d{5}\)))
            |(?<![a-z0-9])v\d
            |(?<![a-z0-9])build[\s._]?\d{4}
            |(?<![a-z0-9])incl?[\s._]*(?:(?:all|\d+)[\s._]*)?(?:dlc|update|patch)
            |(?:(?<![a-z0-9])base[\s._]*)?\+[\s._]*(?:(?:all|\d+)[\s._]*)?(?:dlc|update|patch|bonus)
            |(?<![a-z0-9])(?<notbase>update[\s._]+v?\d|dlcs?(?=[\s._]*(?:$|[\[(-]|v\d|unlocker))|crackfix(?=[\s._]*-))
            |(?<![a-z0-9])repack(?=[\s._]*-)
            |(?<![a-z0-9])nsw2?(?=-|[\s._]for[\s._]pc)
            |(?<![a-z0-9])(?:mac[\s._]?osx?|osx|linux)(?=-)",
        RegexOptions.IgnoreCase | RegexOptions.IgnorePatternWhitespace | RegexOptions.Compiled);

    // Game_Title_eShop_NSW-GROUP
    private static readonly Regex StoreRegex = new(@"[\s._]+(?:eshop|psn)[\s._]*$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    // The only label measured at the end of a scene name: Game_Title_NSW-GROUP
    private static readonly Regex SceneLabelRegex = new(@"(?<![a-z0-9])(?<label>nsw2?)(?=-)", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex BlockRegex = new(@"\[(?<square>[^\[\]]*)\]|\((?<round>[^()]*)\)", RegexOptions.Compiled);
    private static readonly Regex CodeRegex = new(@"NTSC[\s-]?[UJ](?![a-z0-9])|[a-z0-9]+", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex MultiRegex = new(@"(?<![a-z])multi\d*(?![a-z])", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex VersionRegex = new(@"(?<![a-z0-9])(?:v\.?\s?|update[\s._(]*v?|build[\s._]?)(?<version>\d+(?:\.\d+)*[a-z]?)(?![a-z0-9])",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex UpdateRegex = new(@"(?<![a-z])update(?![a-z])", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex DlcRegex = new(@"dlcs?(?![a-z])", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex OnlyRegex = new(@"(?<![a-z])(?:update|dlcs?)[\s._]+only(?![a-z])", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    // [macOS Multi], [MACOSx64 EN], [Linux MULTI PORTABLE], [LinuxRuleZ], Win.And.MacOSX.And.Linux
    private static readonly Regex MacRegex = new(@"(?<![a-z0-9])(?:mac(?:[\s._]?os)?x?(?:x?64|arm(?:64)?)?|osx)(?![a-z0-9])", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex LinuxRegex = new(@"(?<![a-z0-9])linux(?:rulez|x?64)?(?![a-z0-9])", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex WindowsRegex = new(@"(?<![a-z0-9])win(?:dows)?(?:x?64)?(?![a-z0-9])", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex RecompRegex = new(@"\[recomp(?:iled)?\]|(?<![a-z0-9])nsw2?[\s._]for[\s._]pc(?![a-z0-9])", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex MultipleGamesRegex = new(@"\[pack\]|full[\s._-]?set(?![a-z])", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    // The sets of verified dumps, and the GoodTools mark
    private static readonly Regex VerifiedDumpRegex = new(@"(?<![a-z0-9])(?:redump|no-intro)(?![a-z0-9])|\[!\]", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex TitleGroupRegex = new(@"^\S+-(?<group>(?=\w*[a-z])\w+)[\s.]*$", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex DetailsGroupRegex = new(@"-\s*(?<group>(?=\w*[a-z])\w+)[\s.]*(?=[\[(]|$)", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex BlockGroupRegex = new(@"\[(?:(?<group>LinuxRuleZ)!?|(?<group>\w+)\s+Repack)\]", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    // Sony product codes (CUSA01244) and the tag that says there is no group
    private static readonly Regex NotAGroupRegex = new(@"^(?:[A-Z]{4}\d{5}|NOTAG)$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    // A dot stays in a number (1.5) and in an abbreviation (Bros. Melee)
    private static readonly Regex SeparatorRegex = new(@"_|\.(?!\s)(?!(?<=(?<!\d)\d\.)\d(?!\d))", RegexOptions.Compiled);
    private static readonly Regex WhitespaceRegex = new(@"\s+", RegexOptions.Compiled);

    private static readonly Dictionary<string, Region> RegionCodes = new(StringComparer.OrdinalIgnoreCase)
    {
        // Measured
        { "EU", Region.Europe },
        { "EUR", Region.Europe },
        { "PAL", Region.Europe },
        { "US", Region.Usa },
        { "USA", Region.Usa },
        { "NTSCU", Region.Usa },
        { "JP", Region.Japan },
        { "JAP", Region.Japan },
        { "WOR", Region.World },
        { "AUS", Region.Australia },
        { "HK", Region.Unknown },

        // NTSC covers both the USA and Japan
        { "NTSC", Region.Unknown },

        // Not measured
        { "EUROPE", Region.Europe },
        { "NTSCJ", Region.Japan },
        { "JPN", Region.Japan },
        { "JAPAN", Region.Japan },
        { "WORLD", Region.World },
        { "FRANCE", Region.France },
        { "GERMANY", Region.Germany },
        { "SPAIN", Region.Spain },
        { "ITALY", Region.Italy },
        { "UK", Region.UnitedKingdom },
        { "AU", Region.Australia },
        { "AUSTRALIA", Region.Australia },
        { "KR", Region.Korea },
        { "KOR", Region.Korea },
        { "KOREA", Region.Korea },
        { "CN", Region.China },
        { "CHN", Region.China },
        { "CHINA", Region.China },
        { "BR", Region.Brazil },
        { "BRAZIL", Region.Brazil },
        { "ASIA", Region.Unknown },
        { "TW", Region.Unknown }
    };

    private static readonly Dictionary<string, Language> LanguageCodes = new(StringComparer.OrdinalIgnoreCase)
    {
        // Measured
        { "EN", Language.English },
        { "ENG", Language.English },
        { "FR", Language.French },

        // Not measured
        { "DE", Language.German },
        { "GER", Language.German },
        { "ES", Language.Spanish },
        { "SPA", Language.Spanish },
        { "IT", Language.Italian },
        { "ITA", Language.Italian },
        { "JA", Language.Japanese },
        { "KO", Language.Korean },
        { "ZH", Language.Chinese },
        { "PT", Language.Portuguese },
        { "RU", Language.Russian }
    };

    // Codes that name a language, or its country when they open a list of regions
    private static readonly Dictionary<string, Region> CountryCodes = new(StringComparer.OrdinalIgnoreCase)
    {
        { "FR", Region.France },
        { "DE", Region.Germany },
        { "GER", Region.Germany },
        { "ES", Region.Spain },
        { "SPA", Region.Spain },
        { "IT", Region.Italy },
        { "ITA", Region.Italy }
    };

    public static ParsedContentInfo Parse(string releaseTitle, IEnumerable<int> categories = null)
    {
        if (releaseTitle.IsNullOrWhiteSpace())
        {
            return null;
        }

        var labels = LeadingLabelsRegex.Match(releaseTitle);
        var label = labels.Groups["label"].Captures.FirstOrDefault()?.Value;
        var name = releaseTitle.Substring(labels.Length);
        var marker = DetailsRegex.Match(name);
        var detailsStart = FindDetailsStart(name, marker);
        var title = name.Substring(0, detailsStart);
        var details = name.Substring(detailsStart);

        // Game.Title-GROUP: never after a leading label, where [PS2] Spider-Man [EU] would read as a group
        var titleGroup = label == null && (details.Length == 0 || details[0] == '[') ? TitleGroupRegex.Match(title) : Match.Empty;

        if (titleGroup.Success)
        {
            title = title.Substring(0, titleGroup.Groups["group"].Index);
        }

        title = CleanTitle(StoreRegex.Replace(title, string.Empty));

        if (title.Length == 0)
        {
            return null;
        }

        var platform = ParsePlatform(label, details, categories?.ToList() ?? []);
        var version = VersionRegex.Match(details);

        return new ParsedContentInfo
        {
            ReleaseTitle = releaseTitle,
            GameTitle = title,
            PlatformKey = platform?.Key,
            Criteria = ParseCriteria(platform, details),
            Version = version.Success ? version.Groups["version"].Value : null,
            ReleaseGroup = ParseGroup(titleGroup, details),
            Contents = ParseContents(details, (marker.Groups["notbase"].Success && marker.Index == detailsStart) || OnlyRegex.IsMatch(details)),
            HasMultipleGames = MultipleGamesRegex.IsMatch(releaseTitle),
            IsRecomp = RecompRegex.IsMatch(details)
        };
    }

    private static ReleaseCriteria ParseCriteria(PlatformDefinition platform, string details)
    {
        var criteria = new ReleaseCriteria
        {
            IsMultiLanguage = MultiRegex.IsMatch(details),
            Formats = ParseFormats(platform, details),
            IsVerifiedDump = VerifiedDumpRegex.IsMatch(details)
        };

        foreach (var codes in ReadCodeBlocks(details))
        {
            AddRegionsAndLanguages(codes, criteria);
        }

        return criteria;
    }

    // A region block in round brackets starts the details too, unlike "(3D Remake)"
    private static int FindDetailsStart(string name, Match marker)
    {
        var end = marker.Success ? marker.Index : name.Length;
        var regionBlock = BlockRegex.Matches(name).FirstOrDefault(b => b.Groups["round"].Success && HasOnlyKnownCodes(ReadCodes(b)));

        return regionBlock == null ? end : Math.Min(end, regionBlock.Index);
    }

    private static string CleanTitle(string title)
    {
        return WhitespaceRegex.Replace(SeparatorRegex.Replace(title, " "), " ").Trim(' ', '.', ',', '-');
    }

    private static PlatformDefinition ParsePlatform(string label, string details, List<int> categories)
    {
        if (label != null && PlatformCatalog.FindByLabel(label) is { } labelled)
        {
            return labelled;
        }

        // [WIN X64 MULTI]
        var pc = BlockRegex.Matches(details)
            .Where(b => b.Groups["square"].Success)
            .Select(b => PlatformCatalog.FindByLabel(ReadCodes(b).FirstOrDefault() ?? string.Empty))
            .FirstOrDefault(p => p?.Key == PlatformCatalog.PcKey);

        if (pc != null)
        {
            return pc;
        }

        var sceneLabel = SceneLabelRegex.Match(details);

        if (sceneLabel.Success)
        {
            return PlatformCatalog.FindByLabel(sceneLabel.Groups["label"].Value);
        }

        var isMac = MacRegex.IsMatch(details);
        var isLinux = LinuxRegex.IsMatch(details);

        if (isMac || isLinux)
        {
            return FindComputer(isMac, isLinux, WindowsRegex.IsMatch(details));
        }

        // The category never overrides a leading label, even one the catalog does not know
        return label == null ? FindByCategory(categories) : null;
    }

    // One release has one Platform: PC when it names Windows too, none when it names both Mac and Linux
    private static PlatformDefinition FindComputer(bool isMac, bool isLinux, bool isWindows)
    {
        if (isWindows)
        {
            return PlatformCatalog.GetByKey(PlatformCatalog.PcKey);
        }

        return isMac && isLinux ? null : PlatformCatalog.GetByKey(isMac ? PlatformCatalog.MacKey : PlatformCatalog.LinuxKey);
    }

    private static PlatformDefinition FindByCategory(List<int> categories)
    {
        if (categories.Contains(MacCategory))
        {
            return PlatformCatalog.GetByKey(PlatformCatalog.MacKey);
        }

        return categories.Intersect(PcCategories).Any() ? PlatformCatalog.GetByKey(PlatformCatalog.PcKey) : null;
    }

    private static List<string> ParseFormats(PlatformDefinition platform, string details)
    {
        if (platform == null)
        {
            return [];
        }

        return CodeRegex.Matches(details)
            .Select(c => platform.FindFormat(c.Value))
            .Where(f => f != null)
            .Distinct()
            .ToList();
    }

    private static string ParseGroup(Match titleGroup, string details)
    {
        var group = new[] { titleGroup }
            .Concat(DetailsGroupRegex.Matches(details).Reverse())
            .Where(m => m.Success)
            .Select(m => m.Groups["group"].Value)
            .FirstOrDefault(g => !NotAGroupRegex.IsMatch(g) && !IsFormat(g));

        if (group != null)
        {
            return group;
        }

        var blockGroup = BlockGroupRegex.Match(details);

        return blockGroup.Success ? blockGroup.Groups["group"].Value : null;
    }

    private static bool IsFormat(string value)
    {
        return PlatformCatalog.All.Any(p => p.Formats.Contains(value, StringComparer.OrdinalIgnoreCase));
    }

    // A name whose first detail is an update or a DLC does not contain the base game:
    // "Game.Update.v1.2" against "Game (Incl Update v1.2)"
    private static List<ContentType> ParseContents(string details, bool isNotBaseGame)
    {
        var contents = new List<ContentType>();

        if (!isNotBaseGame)
        {
            contents.Add(ContentType.BaseGame);
        }

        if (UpdateRegex.IsMatch(details))
        {
            contents.Add(ContentType.Update);
        }

        if (DlcRegex.IsMatch(details))
        {
            contents.Add(ContentType.Dlc);
        }

        return contents;
    }

    private static IEnumerable<List<string>> ReadCodeBlocks(string details)
    {
        foreach (Match block in BlockRegex.Matches(details))
        {
            var codes = ReadCodes(block);

            // Round brackets also hold free text: "(v1.0 & DLC It Came Back)"
            if (block.Groups["square"].Success || HasOnlyKnownCodes(codes))
            {
                yield return codes;
            }
        }
    }

    private static List<string> ReadCodes(Match block)
    {
        return CodeRegex.Matches(block.Value).Select(c => c.Value.Replace(" ", "").Replace("-", "")).ToList();
    }

    private static bool HasOnlyKnownCodes(List<string> codes)
    {
        return codes.Count > 0 && codes.All(c => RegionCodes.ContainsKey(c) || LanguageCodes.ContainsKey(c) || MultiRegex.IsMatch(c));
    }

    private static void AddRegionsAndLanguages(List<string> codes, ReleaseCriteria criteria)
    {
        for (var i = 0; i < codes.Count; i++)
        {
            if (RegionCodes.TryGetValue(codes[i], out var region) || IsCountry(codes, i, out region))
            {
                criteria.Regions.Add(region);
            }
            else if (LanguageCodes.TryGetValue(codes[i], out var language))
            {
                criteria.Languages.Add(language);
            }
        }

        criteria.Regions = criteria.Regions.Distinct().ToList();
        criteria.Languages = criteria.Languages.Distinct().ToList();
    }

    // FR is a language in [EU-FR], [WIN FR] and [FR], a country in [FR-EUR-USA] and [FR-MULTI]
    private static bool IsCountry(List<string> codes, int index, out Region region)
    {
        region = Region.Unknown;

        return index == 0 &&
               codes.Count > 1 &&
               (RegionCodes.ContainsKey(codes[1]) || MultiRegex.IsMatch(codes[1])) &&
               CountryCodes.TryGetValue(codes[0], out region);
    }
}
