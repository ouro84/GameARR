using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.EnvironmentInfo;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Platforms;

namespace NzbDrone.Core.MediaFiles
{
    public interface IElementLayoutService
    {
        ElementLayout Read(ContentFile file, string path);
    }

    // Says how ES-DE shows a folder as one game: "X.m3u" that holds "X.m3u", or "X.ps3" (user guide of ES-DE,
    // "Directories interpreted as files", read on 2026-12-31), and keeps the suffix of a Mac application. It only reads.
    // In doubt the folder keeps a simple name, and nothing in it changes.
    public class ElementLayoutService : IElementLayoutService
    {
        private static readonly ElementLayout SimpleFolder = new(string.Empty);
        private static readonly StringComparer PathComparer = StringComparer.FromComparison(DiskProviderBase.PathStringComparison);

        private static readonly Regex DiscRegex = new(@"(?<![a-z])(?:disc|disk|cd|dvd)[ ._-]*(?<number>[0-9]{1,2})(?![0-9])(?:[ ._-]*of[ ._-]*(?<count>[0-9]{1,2})(?![0-9]))?", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex CueFileRegex = new(@"^[ \t]*FILE[ \t]+""?(?<name>.+?)""?[ \t]+[^ \t\r\n]+[ \t\r]*$", RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.Multiline);
        private static readonly Regex GdiFileRegex = new(@"^[ \t]*(?:[0-9]+[ \t]+){4}""?(?<name>.+?)""?[ \t]+-?[0-9]+[ \t\r]*$", RegexOptions.Compiled | RegexOptions.Multiline);

        private readonly IDiskProvider _diskProvider;
        private readonly IDiskElementService _diskElementService;
        private readonly IPlatformService _platformService;
        private readonly Logger _logger;

        public ElementLayoutService(IDiskProvider diskProvider, IDiskElementService diskElementService, IPlatformService platformService, Logger logger)
        {
            _diskProvider = diskProvider;
            _diskElementService = diskElementService;
            _platformService = platformService;
            _logger = logger;
        }

        public ElementLayout Read(ContentFile file, string path)
        {
            if (!file.IsFolder)
            {
                return new ElementLayout(file.GetExtension());
            }

            // Nothing tells what it holds
            if (!_diskProvider.FolderExists(path))
            {
                return new ElementLayout(ElementName.GetFolderSuffix(Path.GetFileName(path)));
            }

            var platformKey = _platformService.GetFolders().FirstOrDefault(folder => folder.PlatformId == file.PlatformId)?.PlatformKey;
            var platform = platformKey == null ? null : PlatformCatalog.GetByKey(platformKey);

            if (platform?.Key == PlatformCatalog.MacKey)
            {
                return Path.GetExtension(path).EqualsIgnoreCase(ElementName.MacApplicationSuffix)
                    ? new ElementLayout(ElementName.MacApplicationSuffix)
                    : SimpleFolder;
            }

            try
            {
                if (platform?.Key == PlatformCatalog.Ps3Key)
                {
                    return HoldsPs3Disc(path) ? new ElementLayout(ElementName.Ps3Suffix) : SimpleFolder;
                }

                return platform?.ReadsPlaylists == true ? ReadPlaylist(path, platform) ?? SimpleFolder : SimpleFolder;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                _logger.Warn(ex, "Unable to read the discs of [{0}], its folder has no playlist", path);

                return SimpleFolder;
            }
        }

        // The emulator is given the folder itself: deeper, it would not find the game
        private bool HoldsPs3Disc(string folder)
        {
            return _diskProvider.GetDirectories(folder).Any(path => Path.GetFileName(path).EqualsIgnoreCase(DiskElementService.Ps3GameFolder));
        }

        // Null in doubt, and for a game on one disc
        private ElementLayout ReadPlaylist(string folder, PlatformDefinition platform)
        {
            var files = _diskElementService.GetGameFiles(folder).Select(file => Normalize(folder.GetRelativePath(file))).ToHashSet(PathComparer);
            var playlists = files.Where(IsPlaylist).ToList();

            // The folder is already as ES-DE wants it, whatever the playlist says
            var ownPlaylist = playlists.FirstOrDefault(name => PathComparer.Equals(name, Path.GetFileName(folder)));

            if (ownPlaylist != null)
            {
                return new ElementLayout(ElementName.PlaylistSuffix, ownPlaylist);
            }

            if (playlists.Any())
            {
                return playlists.Count == 1 && ListsDiscs(folder, playlists.Single(), files)
                    ? new ElementLayout(ElementName.PlaylistSuffix, playlists.Single())
                    : null;
            }

            var discs = FindDiscs(folder, files, platform);

            if (discs == null)
            {
                return null;
            }

            var text = string.Concat(discs.Select(disc => disc + "\n"));

            // A name may start as a comment does, or hold a line break
            return ReadEntries(text).SequenceEqual(discs) ? new ElementLayout(ElementName.PlaylistSuffix, null, text) : null;
        }

        // Its entries start from its own folder: in a subfolder, it could not be moved without a change. It may also be the
        // playlist of a soundtrack.
        private bool ListsDiscs(string folder, string playlist, HashSet<string> files)
        {
            if (playlist.Contains('/'))
            {
                return false;
            }

            var entries = ReadEntries(_diskProvider.ReadAllText(Path.Combine(folder, playlist)));

            return entries.Distinct(PathComparer).Count() > 1 &&
                   entries.All(entry => files.Contains(entry) && !IsPlaylist(entry) && IsAnyImage(entry));
        }

        private static List<string> ReadEntries(string playlist)
        {
            return playlist.Split('\n')
                .Select(line => line.Trim())
                .Where(line => line.Length > 0 && line[0] != '#')
                .Select(Normalize)
                .ToList();
        }

        // In their order. Every image of the folder has to be a numbered disc, or a file that the index of a disc names.
        private List<string> FindDiscs(string folder, HashSet<string> files, PlatformDefinition platform)
        {
            var tracks = new HashSet<string>(PathComparer);

            foreach (var index in files.Where(GameFileExtensions.IsIndex))
            {
                var names = ReadTracks(folder, index);

                if (names.Empty() || !names.All(name => files.Contains(name) && tracks.Add(name)))
                {
                    return null;
                }
            }

            var discs = files.Where(file => IsAnyImage(file) && !tracks.Contains(file)).ToList();

            if (discs.Count < 2 || !discs.All(disc => IsOpenedByEmulator(disc, platform)))
            {
                return null;
            }

            var numberedDiscs = discs.Select(disc => (Path: disc, Number: FindDiscNumber(disc, discs.Count))).OrderBy(disc => disc.Number).ToList();

            if (!numberedDiscs.Select(disc => disc.Number).SequenceEqual(Enumerable.Range(1, discs.Count)))
            {
                _logger.Debug("The order of the discs of [{0}] is not certain, no playlist is written", folder);

                return null;
            }

            return numberedDiscs.Select(disc => disc.Path).ToList();
        }

        private List<string> ReadTracks(string folder, string index)
        {
            var regex = Path.GetExtension(index).EqualsIgnoreCase(".gdi") ? GdiFileRegex : CueFileRegex;
            var parent = index.Substring(0, index.LastIndexOf('/') + 1);

            return regex.Matches(_diskProvider.ReadAllText(Path.Combine(folder, index)))
                .Select(match => parent + Normalize(match.Groups["name"].Value))
                .Distinct(PathComparer)
                .ToList();
        }

        // Alone, a .bin file does not tell its tracks
        private static bool IsOpenedByEmulator(string path, PlatformDefinition platform)
        {
            return GameFileExtensions.FindFormat(path, platform) != null && !Path.GetExtension(path).EqualsIgnoreCase(".bin");
        }

        // From the name of the file or of its folder. Zero when it is not certain.
        private static int FindDiscNumber(string path, int count)
        {
            var matches = DiscRegex.Matches(path);
            var numbers = matches.Select(match => int.Parse(match.Groups["number"].Value)).Distinct().ToList();
            var isIncomplete = matches.Any(match => match.Groups["count"].Success && int.Parse(match.Groups["count"].Value) != count);

            return numbers.Count == 1 && !isIncomplete ? numbers.Single() : 0;
        }

        private static bool IsPlaylist(string path)
        {
            return Path.GetExtension(path).EqualsIgnoreCase(ElementName.PlaylistSuffix);
        }

        private static bool IsAnyImage(string path)
        {
            return GameFileExtensions.All.Contains(Path.GetExtension(path));
        }

        // As in the playlists: "/" works on every system
        private static string Normalize(string path)
        {
            var normalizedPath = OsInfo.IsWindows ? path.Replace('\\', '/') : path;

            return normalizedPath.StartsWith("./") ? normalizedPath.Substring(2) : normalizedPath;
        }
    }
}
