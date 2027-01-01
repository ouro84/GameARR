using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.MediaFiles.ContentImport;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Platforms;
using NzbDrone.Core.Tv.Events;

namespace NzbDrone.Core.MediaFiles
{
    public interface IDiskElementService
    {
        DiskElement Find(string path, string platformKey);
        DiskElement FindInLibrary(string path, string platformKey);
        DiskElement FindByName(string path, string defaultPlatformKey = null);
        List<string> GetCandidates(string folder);
        List<string> GetCandidateFolders(string folder);
        List<string> GetCandidateFiles(string folder, string platformKey = null);
        List<string> GetGameFiles(string folder);
        bool HoldsOnlyAccessories(string folder);
        bool IsKeptNextToGame(string fileName);
        bool CanRemove(ContentFile file, out string refusal, GameDeletedEvent deletion = null);
    }

    // The only place that decides what a game is on disk. A platform that is not known stays unknown:
    // the element is read again once the Content gives it.
    public class DiskElementService : IDiskElementService
    {
        public const string Ps3GameFolder = "PS3_GAME";

        private const string WindowsProgramExtension = ".exe";

        // These formats are made of several files: the image is useless without the files next to it
        private static readonly string[] FormatsWithOtherFiles = ["XEX", "RPX", "PKG"];

        // Folders that show a game without any known extension. Not measured on a real release.
        private static readonly Dictionary<string, string[]> FormatFolders = new()
        {
            { "JB", [Ps3GameFolder] },
            { "GOD", ["00005000", "00007000"] }
        };

        // What shows a computer game without its platform. Never a script: it is not imported without the user.
        private static readonly string[] ProgramExtensions = [WindowsProgramExtension, ".dmg", ".appimage"];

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

        // The saves and the save states that the emulators write next to a game, under its name
        private static readonly Regex SaveExtensionRegex = new(@"^\.(?:srm|sav|dsv|rtc|state\d*)$", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex SampleFolderRegex = new(@"^samples?$", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex HiddenFolderRegex = new(@"^(?:[.@#$].*|system volume information)$", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex SystemFolderRegex = new(@"^(?:@eadir|\.@__thumb|\.AppleDouble)$", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex SystemFileRegex = new(@"^(?:\._.*|\.unmanic.*|\.DS_Store|Thumbs\.db|desktop\.ini)$", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex ArchivePartRegex = new(@"^\.(?:[rsz]\d{2}|\d{3})$", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private readonly IDiskProvider _diskProvider;
        private readonly IPlatformService _platformService;
        private readonly IPlatformFolderService _platformFolderService;
        private readonly IPlatformPathService _platformPathService;
        private readonly IMediaFileService _mediaFileService;
        private readonly IConfigService _configService;

        public DiskElementService(IDiskProvider diskProvider,
                                  IPlatformService platformService,
                                  IPlatformFolderService platformFolderService,
                                  IPlatformPathService platformPathService,
                                  IMediaFileService mediaFileService,
                                  IConfigService configService)
        {
            _diskProvider = diskProvider;
            _platformService = platformService;
            _platformFolderService = platformFolderService;
            _platformPathService = platformPathService;
            _mediaFileService = mediaFileService;
            _configService = configService;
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
                return Refuse(path, true, ImportRejectionReason.GameFolder, "Import path holds the folder of a platform");
            }

            // Taken as a whole, this folder would carry away what may be the only copy of another game
            if (_diskProvider.GetFiles(path, true).Any(file => GetFolders(path, file).Any(DiskElementTransferService.IsTemporaryFolder)))
            {
                return Refuse(path, true, ImportRejectionReason.InvalidFilePath, "An interrupted import left a game in this folder");
            }

            return platform == null || platform.AcceptsAnyFormat
                ? FindInFreeFolder(path, platform)
                : FindInConsoleFolder(path, platform);
        }

        // What is linked is directly in the folder of the Platform: a folder is the element, even with one image in it
        public DiskElement FindInLibrary(string path, string platformKey)
        {
            var element = Find(path, platformKey);

            return element.Path.PathEquals(path) ? element : element with { Path = path, IsFolder = true };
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

        public List<string> GetCandidateFiles(string folder, string platformKey = null)
        {
            var platform = platformKey == null ? null : PlatformCatalog.GetByKey(platformKey);

            return _diskProvider.GetFiles(folder, false)
                .Where(path => FindFile(path, platform).Rejection == null)
                .ToList();
        }

        // At any depth, without the known accessories
        public List<string> GetGameFiles(string folder)
        {
            return GetFiles(folder).Where(file => !IsAccessory(folder, file, true)).ToList();
        }

        // Asked before a deletion: anything that is not a known accessory keeps the folder
        public bool HoldsOnlyAccessories(string folder)
        {
            return _diskProvider.GetFiles(folder, true).All(path =>
                IsAccessory(folder, path, false) || SystemFileRegex.IsMatch(Path.GetFileName(path)));
        }

        // A file that has the name of a game by design, and that is not another game
        public bool IsKeptNextToGame(string fileName)
        {
            var extension = Path.GetExtension(fileName);

            return AccessoryExtensions.Contains(extension) || SaveExtensionRegex.IsMatch(extension);
        }

        // The only permission to delete or replace what is on disk. The rows of a deleted Game may already
        // have left the database: its deletion carries them.
        public bool CanRemove(ContentFile file, out string refusal, GameDeletedEvent deletion = null)
        {
            refusal = FindRefusal(file, deletion);

            return refusal == null;
        }

        private string FindRefusal(ContentFile file, GameDeletedEvent deletion)
        {
            // On a disk that is not plugged in, nothing tells what the path really holds
            var unusableReason = _platformPathService.FindUnusableReason(file.PlatformId);

            if (unusableReason != null)
            {
                return unusableReason;
            }

            if (!_platformPathService.TryGetPath(file, out var elementPath))
            {
                return "it is not the name of a file or a folder of its platform";
            }

            // Windows ignores the dots at the end of a name: two different texts may be the same element
            var path = Path.GetFullPath(elementPath);

            if (Holds(path, _configService.RecycleBin))
            {
                return $"it holds the recycling bin, '{_configService.RecycleBin}'";
            }

            if (HoldsLibrary(path))
            {
                return "it holds the folder of a platform";
            }

            var otherPath = GetOtherPaths(file, path, deletion).FirstOrDefault(other => Holds(path, other) || Holds(other, path));

            return otherPath == null ? null : $"another content file is linked to '{otherPath}'";
        }

        private IEnumerable<string> GetOtherPaths(ContentFile file, string path, GameDeletedEvent deletion)
        {
            var folders = _platformService.GetFolders().Where(folder => Holds(folder.Path, path)).ToList();

            return folders.SelectMany(folder => _mediaFileService.GetFilesByPlatform(folder.PlatformId)
                .Concat(deletion?.ContentFiles.Where(f => f.PlatformId == folder.PlatformId) ?? [])
                .Where(other => other.Id != file.Id && other.RelativePath.IsNotNullOrWhiteSpace())
                .Select(other => GetLinkedPath(folder, other)));
        }

        // Not the path to use: a row that names something deeper than an element protects that element too
        private static string GetLinkedPath(PlatformFolder folder, ContentFile file)
        {
            return Path.GetFullPath(Path.Combine(folder.Path, file.RelativePath.Replace('\\', Path.DirectorySeparatorChar)));
        }

        // OsPath compares whole names, and gives true for the same path and false for an empty one
        private static bool Holds(string folder, string path)
        {
            return new OsPath(folder).Contains(new OsPath(path));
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

            var isGame = platform switch
            {
                null => !GameFileExtensions.IsIndex(path) && (GameFileExtensions.All.Contains(extension) || ProgramExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase)),
                { AcceptsAnyFormat: true } => CanBeAlone(path, platform) && extension.IsNotNullOrWhiteSpace() && !AccessoryExtensions.Contains(extension),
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

        // Nothing tells the files of a computer game from the others, except at the top of the release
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

            return CanBeAlone(files.Single(), platform)
                ? Accept(files.Single(), false, files.Single(), platform)
                : RefuseFolder(folder, false);
        }

        // A Windows program may be a part of a Mac or a Linux game, never the whole game
        private static bool CanBeAlone(string path, PlatformDefinition platform)
        {
            var isForAnotherSystem = platform?.Key is PlatformCatalog.MacKey or PlatformCatalog.LinuxKey &&
                                     Path.GetExtension(path).EqualsIgnoreCase(WindowsProgramExtension);

            return !GameFileExtensions.IsIndex(path) && !isForAnotherSystem;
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
            return _platformFolderService.FindHeldBy(folder) != null;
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
