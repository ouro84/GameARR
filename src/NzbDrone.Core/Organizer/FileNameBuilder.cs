using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NzbDrone.Common.Cache;
using NzbDrone.Common.Disk;
using NzbDrone.Common.EnsureThat;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Platforms;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Organizer
{
    public interface IBuildFileNames
    {
        string BuildFileName(Content content, Game game, ContentFile contentFile, string extension = "", NamingConfig namingConfig = null, List<CustomFormat> customFormats = null);
        string BuildFilePath(Content content, Game game, ContentFile contentFile, string extension, NamingConfig namingConfig = null, List<CustomFormat> customFormats = null);
        string BuildPortPath(Game game, int platformId);
        string GetGameFolder(Game game, NamingConfig namingConfig = null);
        string GetPortFolder(Game game, int platformId, NamingConfig namingConfig = null);
        bool RequiresContentTitle();
    }

    public class FileNameBuilder : IBuildFileNames
    {
        private readonly INamingConfigService _namingConfigService;
        private readonly IQualityDefinitionService _qualityDefinitionService;
        private readonly IPlatformService _platformService;
        private readonly ICustomFormatCalculationService _formatCalculator;
        private readonly ICached<bool> _requiresContentTitleCache;

        private static readonly Regex TitleRegex = new Regex(@"(?<escaped>\{\{|\}\})|\{(?<prefix>[- ._\[(]*)(?<token>(?:[a-z0-9]+)(?:(?<separator>[- ._]+)(?:[a-z0-9]+))?)(?::(?<customFormat>[ ,a-z0-9+-]+(?<![- ])))?(?<suffix>[- ._)\]]*)\}",
                                                             RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        public static readonly Regex GameTitleRegex = new Regex(@"(?<token>\{(?:Game)(?<separator>[- ._])(Clean)?Title(The)?(Without)?(Year)?(?::(?<customFormat>[0-9-]+))?\})",
                                                                            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private static readonly Regex FileNameCleanupRegex = new Regex(@"([- ._])(\1)+", RegexOptions.Compiled);
        private static readonly Regex TrimSeparatorsRegex = new Regex(@"[- ._]+$", RegexOptions.Compiled);

        private static readonly Regex ScenifyRemoveChars = new Regex(@"(?<=\s)(,|<|>|\/|\\|;|:|'|""|\||`|’|~|!|\?|@|$|%|^|\*|-|_|=){1}(?=\s)|('|`|’|:|\?|,)(?=(?:(?:s|m|t|ve|ll|d|re)\s)|\s|$)|(\(|\)|\[|\]|\{|\})", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex ScenifyReplaceChars = new Regex(@"[\/]", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private static readonly char[] ContentTitleTrimCharacters = new[] { ' ', '.', '?' };

        private static readonly Regex TitlePrefixRegex = new Regex(@"^(The|An|A) (.*?)((?: *\([^)]+\))*)$", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private static readonly Regex YearRegex = new Regex(@"\(\d{4}\)$", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        // Windows also reserves the superscript digits and a device name followed by any extension
        private static readonly Regex ReservedDeviceNamesRegex = new Regex(@"^(aux|com[1-9\u00B9\u00B2\u00B3]|con|lpt[1-9\u00B9\u00B2\u00B3]|nul|prn)(?:\.|$)", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private static readonly Regex BracketedYearRegex = new Regex(@"\(\{game[- ._]+year\}\)|\[\{game[- ._]+year\}\]", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private static readonly char[] FolderSeparators = new[] { '\\', '/' };

        public static readonly ImmutableArray<string> BadCharacters = ImmutableArray.Create("\\", "/", "<", ">", "?", "*", "|", "\"");
        public static readonly ImmutableArray<string> GoodCharacters = ImmutableArray.Create("+", "+", "", "", "!", "-", "", "");

        public FileNameBuilder(INamingConfigService namingConfigService,
                               IQualityDefinitionService qualityDefinitionService,
                               ICacheManager cacheManager,
                               IPlatformService platformService,
                               ICustomFormatCalculationService formatCalculator)
        {
            _namingConfigService = namingConfigService;
            _qualityDefinitionService = qualityDefinitionService;
            _platformService = platformService;
            _formatCalculator = formatCalculator;
            _requiresContentTitleCache = cacheManager.GetCache<bool>(GetType(), "requiresContentTitle");
        }

        private string BuildFileName(Content content, Game game, ContentFile contentFile, string extension, int maxPath, NamingConfig namingConfig = null, List<CustomFormat> customFormats = null)
        {
            if (namingConfig == null)
            {
                namingConfig = _namingConfigService.GetConfig();
            }

            if (!namingConfig.RenameContents)
            {
                return GetOriginalTitle(contentFile, true) + extension;
            }

            if (namingConfig.StandardContentFormat.IsNullOrWhiteSpace())
            {
                throw new NamingFormatException("Standard content format cannot be empty");
            }

            var maxLength = Math.Min(LongPathSupport.MaxFileNameLength, maxPath) - extension.GetByteCount();
            var components = new List<string>();

            foreach (var splitPattern in SplitFormat(namingConfig.StandardContentFormat, game))
            {
                var tokenHandlers = new Dictionary<string, Func<TokenMatch, string>>(FileNameBuilderTokenEqualityComparer.Instance);
                var patternHasGameTitle = GameTitleRegex.IsMatch(splitPattern);
                var pattern = splitPattern.Replace("...", "{{ellipsis}}");

                AddIdTokens(tokenHandlers, game);
                AddPlatformToken(tokenHandlers, content.PlatformId);
                AddContentFileTokens(tokenHandlers, contentFile, !patternHasGameTitle || contentFile.Id == 0);
                AddQualityTokens(tokenHandlers, game, contentFile);
                AddCustomFormats(tokenHandlers, game, contentFile, customFormats);

                components.Add(FitGameTitle(game.Title, maxLength, title =>
                {
                    AddGameTokens(tokenHandlers, title, game.Year);
                    AddContentTitlePlaceholderTokens(tokenHandlers);

                    var component = ReplaceTokens(pattern, tokenHandlers, namingConfig, true).Trim();
                    var maxContentTitleLength = maxLength - GetLengthWithoutContentTitle(component, namingConfig);

                    AddContentTitleTokens(tokenHandlers, content, maxContentTitleLength);
                    component = ReplaceTokens(component, tokenHandlers, namingConfig).Trim();

                    component = FileNameCleanupRegex.Replace(component, match => match.Captures[0].Value[0].ToString());
                    component = TrimSeparatorsRegex.Replace(component, string.Empty);
                    component = component.Replace("{ellipsis}", "...");

                    return ReplaceReservedDeviceNames(component);
                }));
            }

            return JoinFolders(components) + extension;
        }

        public string BuildFileName(Content content, Game game, ContentFile contentFile, string extension = "", NamingConfig namingConfig = null, List<CustomFormat> customFormats = null)
        {
            return BuildFileName(content, game, contentFile, extension, LongPathSupport.MaxFilePathLength, namingConfig, customFormats);
        }

        public string BuildFilePath(Content content, Game game, ContentFile contentFile, string extension, NamingConfig namingConfig = null, List<CustomFormat> customFormats = null)
        {
            if (!contentFile.IsFolder)
            {
                Ensure.That(extension, () => extension).IsNotNullOrWhiteSpace();
            }

            var portPath = BuildPortPath(game, content.PlatformId);
            var remainingPathLength = LongPathSupport.MaxFilePathLength - portPath.GetByteCount() - 1;
            var fileName = BuildFileName(content, game, contentFile, extension, remainingPathLength, namingConfig, customFormats);

            return Path.Combine(portPath, fileName);
        }

        public string BuildPortPath(Game game, int platformId)
        {
            var path = game.Path;

            if (game.SeasonFolder)
            {
                var portFolder = GetPortFolder(game, platformId);

                portFolder = CleanFileName(portFolder);

                path = Path.Combine(path, portFolder);
            }

            return path;
        }

        public string GetGameFolder(Game game, NamingConfig namingConfig = null)
        {
            if (namingConfig == null)
            {
                namingConfig = _namingConfigService.GetConfig();
            }

            var tokenHandlers = new Dictionary<string, Func<TokenMatch, string>>(FileNameBuilderTokenEqualityComparer.Instance);

            AddIdTokens(tokenHandlers, game);

            return JoinFolders(SplitFormat(namingConfig.GameFolderFormat, game)
                .Select(pattern => BuildFolderName(pattern, game, tokenHandlers, namingConfig)));
        }

        public string GetPortFolder(Game game, int platformId, NamingConfig namingConfig = null)
        {
            if (namingConfig == null)
            {
                namingConfig = _namingConfigService.GetConfig();
            }

            var tokenHandlers = new Dictionary<string, Func<TokenMatch, string>>(FileNameBuilderTokenEqualityComparer.Instance);

            AddIdTokens(tokenHandlers, game);
            AddPlatformToken(tokenHandlers, platformId);

            var pattern = RemoveMissingYear(namingConfig.PortFolderFormat, game);

            return BuildFolderName(pattern, game, tokenHandlers, namingConfig);
        }

        public static string CleanTitle(string title)
        {
            title = title.Replace("&", "and");
            title = ScenifyReplaceChars.Replace(title, " ");
            title = ScenifyRemoveChars.Replace(title, string.Empty);

            return title.RemoveDiacritics();
        }

        public static string TitleThe(string title)
        {
            return TitlePrefixRegex.Replace(title, "$2, $1$3");
        }

        public static string CleanTitleThe(string title)
        {
            if (TitlePrefixRegex.IsMatch(title))
            {
                var splitResult = TitlePrefixRegex.Split(title);
                return $"{CleanTitle(splitResult[2]).Trim()}, {splitResult[1]}{CleanTitle(splitResult[3])}";
            }

            return CleanTitle(title);
        }

        public static string TitleYear(string title, int year)
        {
            // Don't use 0 for the year.
            if (year == 0)
            {
                return title;
            }

            // Regex match in case the year in the title doesn't match the year, for whatever reason.
            if (YearRegex.IsMatch(title))
            {
                return title;
            }

            return $"{title} ({year})";
        }

        public static string CleanTitleTheYear(string title, int year)
        {
            // Don't use 0 for the year.
            if (year == 0)
            {
                return CleanTitleThe(title);
            }

            // Regex match in case the year in the title doesn't match the year, for whatever reason.
            if (YearRegex.IsMatch(title))
            {
                var splitReturn = YearRegex.Split(title);
                var yearMatch = YearRegex.Match(title);
                return $"{CleanTitleThe(splitReturn[0].Trim())} {yearMatch.Value[1..5]}";
            }

            return $"{CleanTitleThe(title)} {year}";
        }

        public static string TitleWithoutYear(string title)
        {
            title = YearRegex.Replace(title, "");

            return title;
        }

        public static string TitleFirstCharacter(string title)
        {
            if (char.IsLetterOrDigit(title[0]))
            {
                return title.Substring(0, 1).ToUpper().RemoveDiacritics()[0].ToString();
            }

            // Try the second character if the first was non alphanumeric
            if (title.Length > 1 && char.IsLetterOrDigit(title[1]))
            {
                return title.Substring(1, 1).ToUpper().RemoveDiacritics()[0].ToString();
            }

            // Default to "_" if no alphanumeric character can be found in the first 2 positions
            return "_";
        }

        public static string CleanFileName(string name)
        {
            return CleanFileName(name, NamingConfig.Default);
        }

        public static string CleanFolderName(string name)
        {
            name = FileNameCleanupRegex.Replace(name, match => match.Captures[0].Value[0].ToString());

            return name.Trim(' ', '.');
        }

        public bool RequiresContentTitle()
        {
            var namingConfig = _namingConfigService.GetConfig();
            var pattern = namingConfig.StandardContentFormat;

            if (!namingConfig.RenameContents)
            {
                return false;
            }

            return _requiresContentTitleCache.Get(pattern, () =>
            {
                var matches = TitleRegex.Matches(pattern);

                foreach (Match match in matches)
                {
                    var token = match.Groups["token"].Value;

                    if (FileNameBuilderTokenEqualityComparer.Instance.Equals(token, "{Content Title}") ||
                        FileNameBuilderTokenEqualityComparer.Instance.Equals(token, "{Content CleanTitle}"))
                    {
                        return true;
                    }
                }

                return false;
            });
        }

        private string BuildFolderName(string pattern, Game game, Dictionary<string, Func<TokenMatch, string>> tokenHandlers, NamingConfig namingConfig)
        {
            return FitGameTitle(game.Title, LongPathSupport.MaxFileNameLength, title =>
            {
                AddGameTokens(tokenHandlers, title, game.Year);

                var folderName = CleanFolderName(ReplaceTokens(pattern, tokenHandlers, namingConfig));

                // "_" is the whole name when the first-character token finds no letter or digit
                if (folderName != "_")
                {
                    folderName = TrimSeparatorsRegex.Replace(folderName, string.Empty);
                }

                folderName = folderName.Replace("{ellipsis}", "...");

                return ReplaceReservedDeviceNames(folderName);
            });
        }

        // Cuts the title, never the year or the other tokens, until the name fits in maxLength bytes
        private static string FitGameTitle(string title, int maxLength, Func<string, string> buildName)
        {
            var name = buildName(title);
            var excess = name.GetByteCount() - maxLength;

            while (excess > 0)
            {
                title = title.Truncate(title.GetByteCount() - excess).TrimEnd(' ', '.');

                if (title.IsNullOrWhiteSpace())
                {
                    break;
                }

                name = buildName(title);
                excess = name.GetByteCount() - maxLength;
            }

            return name;
        }

        private static IEnumerable<string> SplitFormat(string format, Game game)
        {
            return RemoveMissingYear(format, game).Split(FolderSeparators, StringSplitOptions.RemoveEmptyEntries);
        }

        // An empty value leaves an empty name, which would turn the rest into an absolute path
        private static string JoinFolders(IEnumerable<string> names)
        {
            return string.Join(Path.DirectorySeparatorChar.ToString(), names.Where(name => name.IsNotNullOrWhiteSpace()));
        }

        // The brackets belong to the format, not to the token: "{Game Title} ({Game Year})"
        private static string RemoveMissingYear(string format, Game game)
        {
            return game.Year == 0 ? BracketedYearRegex.Replace(format, string.Empty) : format;
        }

        private void AddGameTokens(Dictionary<string, Func<TokenMatch, string>> tokenHandlers, string title, int year)
        {
            tokenHandlers["{Game Title}"] = m => Truncate(title, m.CustomFormat);
            tokenHandlers["{Game CleanTitle}"] = m => Truncate(CleanTitle(title), m.CustomFormat);
            tokenHandlers["{Game TitleYear}"] = m => Truncate(TitleYear(title, year), m.CustomFormat);
            tokenHandlers["{Game CleanTitleYear}"] = m => Truncate(CleanTitle(TitleYear(title, year)), m.CustomFormat);
            tokenHandlers["{Game TitleWithoutYear}"] = m => Truncate(TitleWithoutYear(title), m.CustomFormat);
            tokenHandlers["{Game CleanTitleWithoutYear}"] = m => Truncate(CleanTitle(TitleWithoutYear(title)), m.CustomFormat);
            tokenHandlers["{Game TitleThe}"] = m => Truncate(TitleThe(title), m.CustomFormat);
            tokenHandlers["{Game CleanTitleThe}"] = m => Truncate(CleanTitleThe(title), m.CustomFormat);
            tokenHandlers["{Game TitleTheYear}"] = m => Truncate(TitleYear(TitleThe(title), year), m.CustomFormat);
            tokenHandlers["{Game CleanTitleTheYear}"] = m => Truncate(CleanTitleTheYear(title, year), m.CustomFormat);
            tokenHandlers["{Game TitleTheWithoutYear}"] = m => Truncate(TitleWithoutYear(TitleThe(title)), m.CustomFormat);
            tokenHandlers["{Game CleanTitleTheWithoutYear}"] = m => Truncate(CleanTitleThe(TitleWithoutYear(title)), m.CustomFormat);
            tokenHandlers["{Game TitleFirstCharacter}"] = m => Truncate(TitleFirstCharacter(TitleThe(title)), m.CustomFormat);
            tokenHandlers["{Game Year}"] = m => year == 0 ? string.Empty : year.ToString();
        }

        private void AddPlatformToken(Dictionary<string, Func<TokenMatch, string>> tokenHandlers, int platformId)
        {
            tokenHandlers["{Platform}"] = m => Truncate(_platformService.GetById(platformId).Name, m.CustomFormat);
        }

        private void AddContentTitlePlaceholderTokens(Dictionary<string, Func<TokenMatch, string>> tokenHandlers)
        {
            tokenHandlers["{Content Title}"] = m => null;
            tokenHandlers["{Content CleanTitle}"] = m => null;
        }

        private void AddContentTitleTokens(Dictionary<string, Func<TokenMatch, string>> tokenHandlers, Content content, int maxLength)
        {
            tokenHandlers["{Content Title}"] = m => GetContentTitle(content.Title, maxLength, m.CustomFormat);
            tokenHandlers["{Content CleanTitle}"] = m => GetContentTitle(CleanTitle(content.Title), maxLength, m.CustomFormat);
        }

        private void AddContentFileTokens(Dictionary<string, Func<TokenMatch, string>> tokenHandlers, ContentFile contentFile, bool useCurrentFilenameAsFallback)
        {
            tokenHandlers["{Original Title}"] = m => GetOriginalTitle(contentFile, useCurrentFilenameAsFallback);
            tokenHandlers["{Original Filename}"] = m => GetOriginalFileName(contentFile, useCurrentFilenameAsFallback);
            tokenHandlers["{Release Group}"] = m => Truncate(contentFile.ReleaseGroup, m.CustomFormat);
            tokenHandlers["{Release Hash}"] = m => contentFile.ReleaseHash ?? string.Empty;
        }

        private void AddQualityTokens(Dictionary<string, Func<TokenMatch, string>> tokenHandlers, Game game, ContentFile contentFile)
        {
            var qualityTitle = _qualityDefinitionService.Get(contentFile.Quality.Quality).Title;
            var qualityProper = GetQualityProper(contentFile.Quality);
            var qualityReal = GetQualityReal(game, contentFile.Quality);

            tokenHandlers["{Quality Full}"] = m => string.Format("{0} {1} {2}", qualityTitle, qualityProper, qualityReal);
            tokenHandlers["{Quality Title}"] = m => qualityTitle;
            tokenHandlers["{Quality Proper}"] = m => qualityProper;
            tokenHandlers["{Quality Real}"] = m => qualityReal;
        }

        private void AddCustomFormats(Dictionary<string, Func<TokenMatch, string>> tokenHandlers, Game game, ContentFile contentFile, List<CustomFormat> customFormats = null)
        {
            if (customFormats == null)
            {
                contentFile.Game = game;
                customFormats = _formatCalculator.ParseCustomFormat(contentFile, game);
            }

            tokenHandlers["{Custom Formats}"] = m => GetCustomFormatsToken(customFormats, m.CustomFormat);
            tokenHandlers["{Custom Format}"] = m =>
            {
                if (m.CustomFormat.IsNullOrWhiteSpace())
                {
                    return string.Empty;
                }

                return customFormats.FirstOrDefault(x => x.IncludeCustomFormatWhenRenaming && x.Name == m.CustomFormat)?.ToString() ?? string.Empty;
            };
        }

        private void AddIdTokens(Dictionary<string, Func<TokenMatch, string>> tokenHandlers, Game game)
        {
            tokenHandlers["{IgdbId}"] = m => game.IgdbId.ToString();
        }

        private string GetCustomFormatsToken(List<CustomFormat> customFormats, string filter)
        {
            var tokens = customFormats.Where(x => x.IncludeCustomFormatWhenRenaming).ToList();

            var filteredTokens = tokens;

            if (filter.IsNotNullOrWhiteSpace())
            {
                if (filter.StartsWith("-"))
                {
                    var splitFilter = filter.Substring(1).Split(',');
                    filteredTokens = tokens.Where(c => !splitFilter.Contains(c.Name)).ToList();
                }
                else
                {
                    var splitFilter = filter.Split(',');
                    filteredTokens = tokens.Where(c => splitFilter.Contains(c.Name)).ToList();
                }
            }

            return string.Join(" ", filteredTokens);
        }

        private string ReplaceTokens(string pattern, Dictionary<string, Func<TokenMatch, string>> tokenHandlers, NamingConfig namingConfig, bool escape = false)
        {
            return TitleRegex.Replace(pattern, match => ReplaceToken(match, tokenHandlers, namingConfig, escape));
        }

        private string ReplaceToken(Match match, Dictionary<string, Func<TokenMatch, string>> tokenHandlers, NamingConfig namingConfig, bool escape)
        {
            if (match.Groups["escaped"].Success)
            {
                if (escape)
                {
                    return match.Value;
                }
                else if (match.Value == "{{")
                {
                    return "{";
                }
                else if (match.Value == "}}")
                {
                    return "}";
                }
            }

            var tokenMatch = new TokenMatch
            {
                RegexMatch = match,
                Prefix = match.Groups["prefix"].Value,
                Separator = match.Groups["separator"].Value,
                Suffix = match.Groups["suffix"].Value,
                Token = match.Groups["token"].Value,
                CustomFormat = match.Groups["customFormat"].Value
            };

            if (tokenMatch.CustomFormat.IsNullOrWhiteSpace())
            {
                tokenMatch.CustomFormat = null;
            }

            var tokenHandler = tokenHandlers.GetValueOrDefault(tokenMatch.Token, m => string.Empty);

            var replacementText = tokenHandler(tokenMatch);

            if (replacementText == null)
            {
                // Preserve original token if handler returned null
                return match.Value;
            }

            replacementText = replacementText.Trim();

            if (tokenMatch.Token.All(t => !char.IsLetter(t) || char.IsLower(t)))
            {
                replacementText = replacementText.ToLower();
            }
            else if (tokenMatch.Token.All(t => !char.IsLetter(t) || char.IsUpper(t)))
            {
                replacementText = replacementText.ToUpper();
            }

            if (!tokenMatch.Separator.IsNullOrWhiteSpace())
            {
                replacementText = replacementText.Replace(" ", tokenMatch.Separator);
            }

            replacementText = CleanFileName(replacementText, namingConfig);

            if (!replacementText.IsNullOrWhiteSpace())
            {
                replacementText = tokenMatch.Prefix + replacementText + tokenMatch.Suffix;
            }

            if (escape)
            {
                replacementText = replacementText.Replace("{", "{{").Replace("}", "}}");
            }

            return replacementText;
        }

        private string GetContentTitle(string title, int maxLength, string formatter)
        {
            title = title.TrimEnd(ContentTitleTrimCharacters);

            var maxFormatterLength = GetMaxLengthFromFormatter(formatter);

            if (maxFormatterLength > 0)
            {
                maxLength = Math.Min(maxLength, maxFormatterLength);
            }

            if (title.GetByteCount() <= maxLength)
            {
                return title;
            }

            return $"{title.Truncate(maxLength - 3).TrimEnd(' ', '.')}{{ellipsis}}";
        }

        private string GetQualityProper(QualityModel quality)
        {
            if (quality.Revision.Version > 1)
            {
                return "Proper";
            }

            return string.Empty;
        }

        private string GetQualityReal(Game game, QualityModel quality)
        {
            if (quality.Revision.Real > 0)
            {
                return "REAL";
            }

            return string.Empty;
        }

        private string GetOriginalTitle(ContentFile contentFile, bool useCurrentFilenameAsFallback)
        {
            if (contentFile.SceneName.IsNullOrWhiteSpace())
            {
                return CleanFileName(GetOriginalFileName(contentFile, useCurrentFilenameAsFallback));
            }

            return CleanFileName(contentFile.SceneName);
        }

        private string GetOriginalFileName(ContentFile contentFile, bool useCurrentFilenameAsFallback)
        {
            if (!useCurrentFilenameAsFallback)
            {
                return string.Empty;
            }

            var path = contentFile.RelativePath.IsNullOrWhiteSpace() ? contentFile.Path : contentFile.RelativePath;

            return contentFile.IsFolder ? Path.GetFileName(path) : Path.GetFileNameWithoutExtension(path);
        }

        private int GetLengthWithoutContentTitle(string pattern, NamingConfig namingConfig)
        {
            var tokenHandlers = new Dictionary<string, Func<TokenMatch, string>>(FileNameBuilderTokenEqualityComparer.Instance);
            tokenHandlers["{Content Title}"] = m => string.Empty;
            tokenHandlers["{Content CleanTitle}"] = m => string.Empty;
            tokenHandlers["{ellipsis}"] = m => "...";

            var result = ReplaceTokens(pattern, tokenHandlers, namingConfig);

            return result.GetByteCount();
        }

        private string ReplaceReservedDeviceNames(string input)
        {
            // Replace reserved windows device names with an alternative
            return ReservedDeviceNamesRegex.Replace(input, "$1_");
        }

        private static string CleanFileName(string name, NamingConfig namingConfig)
        {
            var result = name;

            if (namingConfig.ReplaceIllegalCharacters)
            {
                // Smart replaces a colon followed by a space with space dash space for a better appearance
                if (namingConfig.ColonReplacementFormat == ColonReplacementFormat.Smart)
                {
                    result = result.Replace(": ", " - ");
                    result = result.Replace(":", "-");
                }
                else
                {
                    var replacement = string.Empty;

                    switch (namingConfig.ColonReplacementFormat)
                    {
                        case ColonReplacementFormat.Dash:
                            replacement = "-";
                            break;
                        case ColonReplacementFormat.SpaceDash:
                            replacement = " -";
                            break;
                        case ColonReplacementFormat.SpaceDashSpace:
                            replacement = " - ";
                            break;
                        case ColonReplacementFormat.Custom:
                            replacement = namingConfig.CustomColonReplacementFormat;
                            break;
                    }

                    result = result.Replace(":", replacement);
                }
            }
            else
            {
                result = result.Replace(":", string.Empty);
            }

            for (var i = 0; i < BadCharacters.Length; i++)
            {
                result = result.Replace(BadCharacters[i], namingConfig.ReplaceIllegalCharacters ? GoodCharacters[i] : string.Empty);
            }

            return result.TrimStart(' ', '.').TrimEnd(' ');
        }

        private string Truncate(string input, string formatter)
        {
            if (input.IsNullOrWhiteSpace())
            {
                return string.Empty;
            }

            var maxLength = GetMaxLengthFromFormatter(formatter);

            if (maxLength == 0 || input.Length <= Math.Abs(maxLength))
            {
                return input;
            }

            if (maxLength < 0)
            {
                return $"{{ellipsis}}{input.Reverse().Truncate(Math.Abs(maxLength) - 3).TrimEnd(' ', '.').Reverse()}";
            }

            return $"{input.Truncate(maxLength - 3).TrimEnd(' ', '.')}{{ellipsis}}";
        }

        private int GetMaxLengthFromFormatter(string formatter)
        {
            int.TryParse(formatter, out var maxCustomLength);

            return maxCustomLength;
        }
    }

    internal sealed class TokenMatch
    {
        public Match RegexMatch { get; set; }
        public string Prefix { get; set; }
        public string Separator { get; set; }
        public string Suffix { get; set; }
        public string Token { get; set; }
        public string CustomFormat { get; set; }
    }

    public enum ColonReplacementFormat
    {
        Delete = 0,
        Dash = 1,
        SpaceDash = 2,
        SpaceDashSpace = 3,
        Smart = 4,
        Custom = 5
    }
}
