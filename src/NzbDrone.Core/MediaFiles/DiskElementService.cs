using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.MediaFiles.ContentImport;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Platforms;
using NzbDrone.Core.RootFolders;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.MediaFiles
{
    public interface IDiskElementService
    {
        DiskElement Find(string path, string platformKey);
        DiskElement FindByName(string path, string defaultPlatformKey = null);
        List<string> GetCandidates(string folder);
        List<string> GetCandidateFolders(string folder);
        List<string> GetCandidateFiles(string folder);
        bool HoldsOnlyAccessories(string folder);
        bool CanRemove(Game game, string path);
    }

    // The only place that decides what a game is on disk. A platform that is not known stays unknown:
    // the element is read again once the Content gives it.
    public class DiskElementService : IDiskElementService
    {
        // These formats are made of several files: the image is useless without the files next to it
        private static readonly string[] FormatsWithOtherFiles = ["XEX", "RPX", "PKG"];

        // Folders that show a game without any known extension. Not measured on a real release.
        private static readonly Dictionary<string, string[]> FormatFolders = new()
        {
            { "JB", ["PS3_GAME"] },
            { "GOD", ["00005000", "00007000"] }
        };

        private static readonly HashSet<string> AccessoryExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".nfo",
            ".sfv",
            ".txt",
            ".url",
            ".bmp",
            ".gif",
            ".jpeg",
            ".jpg",
            ".png",
            ".webp"
        };

        private static readonly Regex SampleFolderRegex = new(@"^samples?$", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex HiddenFolderRegex = new(@"^(?:[.@#$].*|system volume information)$", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex SystemFolderRegex = new(@"^(?:@eadir|\.@__thumb|\.AppleDouble)$", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex SystemFileRegex = new(@"^(?:\._.*|\.unmanic.*|\.DS_Store|Thumbs\.db|desktop\.ini)$", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex ArchivePartRegex = new(@"^\.(?:[rsz]\d{2}|\d{3})$", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private readonly IDiskProvider _diskProvider;
        private readonly IGameService _gameService;
        private readonly IRootFolderService _rootFolderService;
        private readonly IPlatformFolderService _platformFolderService;

        public DiskElementService(IDiskProvider diskProvider, IGameService gameService, IRootFolderService rootFolderService, IPlatformFolderService platformFolderService)
        {
            _diskProvider = diskProvider;
            _gameService = gameService;
            _rootFolderService = rootFolderService;
            _platformFolderService = platformFolderService;
        }

        public DiskElement Find(string path, string platformKey)
        {
            var platform = platformKey == null ? null : PlatformCatalog.GetByKey(platformKey);

            if (!_diskProvider.FolderExists(path))
            {
                return FindFile(path, platform);
            }

            if (HoldsLibrary(path))
            {
                return Refuse(path, true, ImportRejectionReason.GameFolder, "Import path holds a game folder, a root folder or a platform folder");
            }

            // Taken as a whole, this folder would carry away what may be the only copy of another game
            if (_diskProvider.GetFiles(path, true).Any(file => GetFolders(path, file).Any(DiskElementTransferService.IsTemporaryFolder)))
            {
                return Refuse(path, true, ImportRejectionReason.InvalidFilePath, "An interrupted import left a game in this folder");
            }

            return platform == null || platform.Key == PlatformCatalog.PcKey
                ? FindInFreeFolder(path, platform)
                : FindInConsoleFolder(path, platform);
        }

        public DiskElement FindByName(string path, string defaultPlatformKey = null)
        {
            var name = _diskProvider.FolderExists(path) ? Path.GetFileName(path) : Path.GetFileNameWithoutExtension(path);

            return Find(path, GameReleaseParser.Parse(name)?.PlatformKey ?? defaultPlatformKey);
        }

        public List<string> GetCandidates(string folder)
        {
            return GetCandidateFolders(folder).Concat(GetCandidateFiles(folder)).ToList();
        }

        public List<string> GetCandidateFolders(string folder)
        {
            return _diskProvider.GetDirectories(folder)
                .Where(path => !HiddenFolderRegex.IsMatch(Path.GetFileName(path)))
                .ToList();
        }

        public List<string> GetCandidateFiles(string folder)
        {
            return _diskProvider.GetFiles(folder, false)
                .Where(path => FindFile(path, null).Rejection == null)
                .ToList();
        }

        // Asked before a deletion: anything that is not a known accessory keeps the folder
        public bool HoldsOnlyAccessories(string folder)
        {
            return _diskProvider.GetFiles(folder, true).All(path =>
                IsAccessory(folder, path, false) || SystemFileRegex.IsMatch(Path.GetFileName(path)));
        }

        // Asked before a game is replaced or deleted: only what is inside the folder of its Game, and
        // never something that holds another Game, a root folder or the folder of a Platform
        public bool CanRemove(Game game, string path)
        {
            var fullPath = Path.GetFullPath(path);

            return game.Path.IsParentPath(fullPath) && !HoldsLibrary(fullPath);
        }

        private static DiskElement FindFile(string path, PlatformDefinition platform)
        {
            var extension = Path.GetExtension(path);

            if (SystemFileRegex.IsMatch(Path.GetFileName(path)))
            {
                return Refuse(path, false, ImportRejectionReason.InvalidFilePath, "Invalid game file, it is a file of the operating system");
            }

            if (IsArchive(path, platform))
            {
                return Refuse(path, false, ImportRejectionReason.ArchiveFile, "Found archive file, might need to be extracted");
            }

            var isGame = platform?.Key switch
            {
                null => !GameFileExtensions.IsIndex(path) && (GameFileExtensions.All.Contains(extension) || extension.EqualsIgnoreCase(".exe")),
                PlatformCatalog.PcKey => !GameFileExtensions.IsIndex(path) && extension.IsNotNullOrWhiteSpace() && !AccessoryExtensions.Contains(extension),
                _ => GameFileExtensions.IsImage(path, platform)
            };

            return isGame
                ? Accept(path, false, path, platform)
                : Refuse(path, false, ImportRejectionReason.UnsupportedExtension, $"Invalid game file, unsupported extension: '{extension}'");
        }

        private DiskElement FindInConsoleFolder(string folder, PlatformDefinition platform)
        {
            var files = GetFiles(folder);

            foreach (var format in platform.Formats)
            {
                if (FormatFolders.TryGetValue(format, out var names) &&
                    files.Any(file => GetFolders(folder, file).Any(name => names.Contains(name, StringComparer.OrdinalIgnoreCase))))
                {
                    return new DiskElement(folder, true, format);
                }
            }

            files.RemoveAll(file => IsAccessory(folder, file, true));

            var images = files.Where(file => GameFileExtensions.IsImage(file, platform)).ToList();
            var indexes = files.Where(GameFileExtensions.IsIndex).ToList();
            var hasOtherFiles = files.Any(file => !GameFileExtensions.IsImage(file, platform) &&
                                                  !GameFileExtensions.IsIndex(file) &&
                                                  !IsArchive(file, platform));

            if (images.Count == 1 && indexes.Empty())
            {
                var image = images.Single();
                var needsOtherFiles = FormatsWithOtherFiles.Contains(GameFileExtensions.FindFormat(image, platform));

                return needsOtherFiles && hasOtherFiles
                    ? Accept(folder, true, image, platform)
                    : Accept(image, false, image, platform);
            }

            // An index may name files that the formats of the platform do not list, as the .bin files of a PS2 game
            if (images.Any() || (indexes.Any() && hasOtherFiles))
            {
                var format = indexes.Concat(images)
                    .Select(file => GameFileExtensions.FindFormat(file, platform))
                    .FirstOrDefault(f => f != null);

                return new DiskElement(folder, true, format);
            }

            return RefuseFolder(folder, files.Any(file => IsArchive(file, platform)));
        }

        // Nothing tells the files of a PC game from the others, except at the top of the release
        private DiskElement FindInFreeFolder(string folder, PlatformDefinition platform)
        {
            var files = GetFiles(folder).Where(file => !IsAccessory(folder, file, false)).ToList();

            if (files.All(file => IsArchive(file, platform)))
            {
                return RefuseFolder(folder, files.Any());
            }

            if (files.Count > 1)
            {
                return new DiskElement(folder, true);
            }

            return GameFileExtensions.IsIndex(files.Single())
                ? RefuseFolder(folder, false)
                : Accept(files.Single(), false, files.Single(), platform);
        }

        private List<string> GetFiles(string folder)
        {
            return _diskProvider.GetFiles(folder, true)
                .Where(file => !SystemFileRegex.IsMatch(Path.GetFileName(file)))
                .Where(file => GetFolders(folder, file).All(name => !SystemFolderRegex.IsMatch(name)))
                .ToList();
        }

        // Inside the folder of a Platform is not refused here: its own elements are read and removed too
        private bool HoldsLibrary(string folder)
        {
            return _gameService.GetAllGamePaths().Values
                .Concat(_rootFolderService.All().Select(rootFolder => rootFolder.Path))
                .Any(path => folder.PathEquals(path) || folder.IsParentPath(path)) ||
                   _platformFolderService.FindHeldBy(folder) != null;
        }

        private static bool IsAccessory(string folder, string file, bool atAnyDepth)
        {
            var folders = GetFolders(folder, file);

            if (folders.Any() && SampleFolderRegex.IsMatch(folders.First()))
            {
                return true;
            }

            return (atAnyDepth || folders.Empty()) && AccessoryExtensions.Contains(Path.GetExtension(file));
        }

        private static bool IsArchive(string path, PlatformDefinition platform)
        {
            var extension = Path.GetExtension(path);

            if (platform == null ? GameFileExtensions.All.Contains(extension) : GameFileExtensions.IsImage(path, platform))
            {
                return false;
            }

            return FileExtensions.ArchiveExtensions.Contains(extension) || ArchivePartRegex.IsMatch(extension);
        }

        private static string[] GetFolders(string folder, string file)
        {
            return folder.GetRelativePath(file).Split('\\', '/').SkipLast(1).ToArray();
        }

        private static DiskElement Accept(string path, bool isFolder, string image, PlatformDefinition platform)
        {
            return new DiskElement(path, isFolder, platform == null ? null : GameFileExtensions.FindFormat(image, platform));
        }

        private static DiskElement RefuseFolder(string folder, bool holdsArchives)
        {
            return holdsArchives
                ? Refuse(folder, true, ImportRejectionReason.ArchiveFile, "Found archive file, might need to be extracted")
                : Refuse(folder, true, ImportRejectionReason.NoGameFile, "No game file was found in the folder");
        }

        private static DiskElement Refuse(string path, bool isFolder, ImportRejectionReason reason, string message)
        {
            return new DiskElement(path, isFolder, null, new ImportRejection(reason, message));
        }
    }
}
