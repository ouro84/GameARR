using System.Collections.Generic;
using System.IO;
using System.Linq;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Platforms;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.MediaFiles
{
    public interface ILibraryElementService
    {
        List<DiskElement> FindUnlinked(PlatformFolder folder);
        string FindLinkRefusal(string path, List<Content> contents);
        void EnsureFree(int platformId, string name, bool isFolder, List<Content> contents, string sourcePath);
    }

    // The folder of a Platform is shared by all its Games, and by files that GameARR does not know:
    // these answers keep a Game from taking what is not its own
    public class LibraryElementService : ILibraryElementService
    {
        private readonly IMediaFileService _mediaFileService;
        private readonly IDiskElementService _diskElementService;
        private readonly IPlatformPathService _platformPathService;
        private readonly IDiskProvider _diskProvider;

        public LibraryElementService(IMediaFileService mediaFileService,
                                     IDiskElementService diskElementService,
                                     IPlatformPathService platformPathService,
                                     IDiskProvider diskProvider)
        {
            _mediaFileService = mediaFileService;
            _diskElementService = diskElementService;
            _platformPathService = platformPathService;
            _diskProvider = diskProvider;
        }

        // The files and the folders that may be a game and that no Game of the Platform has
        public List<DiskElement> FindUnlinked(PlatformFolder folder)
        {
            var linkedNames = GetLinkedNames(_mediaFileService.GetFilesByPlatform(folder.PlatformId));

            return _diskElementService.GetCandidateFolders(folder.Path).Select(path => new DiskElement(path, true))
                .Concat(_diskElementService.GetCandidateFiles(folder.Path, folder.PlatformKey).Select(path => new DiskElement(path, false)))
                .Where(element => ElementName.IsValid(Path.GetFileName(element.Path)) && !linkedNames.Contains(ElementName.GetKey(Path.GetFileName(element.Path))))
                .ToList();
        }

        // Null when these Contents may be linked to this path, or when it is not in the folder of a Platform
        public string FindLinkRefusal(string path, List<Content> contents)
        {
            var folder = _platformPathService.FindByElementPath(path);

            if (folder == null)
            {
                return null;
            }

            if (contents.Any(content => content.PlatformId != folder.PlatformId))
            {
                return $"It is in the folder of another platform, {folder.PlatformName}";
            }

            if (!folder.Path.PathEquals(path.GetParentPath()))
            {
                return $"It is not directly in the folder of {folder.PlatformName}, '{folder.Path}'";
            }

            var key = ElementName.GetKey(Path.GetFileName(path.GetCleanPath()));
            var linkedFile = _mediaFileService.GetFilesByPlatform(folder.PlatformId)
                .FirstOrDefault(file => file.RelativePath.IsNotNullOrWhiteSpace() && ElementName.GetKey(file.RelativePath) == key && !CanBeLinkedAgain(file, contents));

            return linkedFile == null ? null : $"It is already linked to {GetOwner(linkedFile)}";
        }

        // Refuses an element that has the name of another one, whatever their extensions, their case or their types.
        // The elements of these Contents do not count: they are renamed or replaced. Neither does a save or a note next to
        // the game: it keeps its own name, and nothing is written over it.
        public void EnsureFree(int platformId, string name, bool isFolder, List<Content> contents, string sourcePath)
        {
            var folder = _platformPathService.GetFolder(platformId);
            var files = _mediaFileService.GetFilesByPlatform(platformId)
                .Where(file => file.RelativePath.IsNotNullOrWhiteSpace())
                .ToLookup(file => contents.Any(content => content.ContentFileId == file.Id));
            var linkedFile = files[false].FirstOrDefault(file => ElementName.AreAlike(name, isFolder, file.RelativePath, file.IsFolder));

            if (linkedFile != null)
            {
                throw new DestinationAlreadyExistsException($"'{name}' has the same name as '{linkedFile.RelativePath}', which is linked to {GetOwner(linkedFile)}");
            }

            var ownNames = GetLinkedNames(files[true]);
            var unknownElement = FindElements(folder)
                .Where(element => !element.Path.PathEquals(sourcePath) && !ownNames.Contains(ElementName.GetKey(element.Name)))
                .Where(element => element.IsFolder || !_diskElementService.IsKeptNextToGame(element.Name))
                .FirstOrDefault(element => ElementName.AreAlike(name, isFolder, element.Name, element.IsFolder));

            if (unknownElement != default)
            {
                throw new DestinationAlreadyExistsException($"'{name}' has the same name as '{unknownElement.Path}', which is not linked to any game");
            }
        }

        private IEnumerable<(string Path, string Name, bool IsFolder)> FindElements(string folder)
        {
            return _diskProvider.GetFiles(folder, false).Select(path => (path, Path.GetFileName(path), false))
                .Concat(_diskProvider.GetDirectories(folder).Select(path => (path, Path.GetFileName(path), true)))
                .Where(element => !DiskElementTransferService.IsTemporaryFolder(element.Item2));
        }

        private static HashSet<string> GetLinkedNames(IEnumerable<ContentFile> files)
        {
            return files.Where(file => file.RelativePath.IsNotNullOrWhiteSpace()).Select(file => ElementName.GetKey(file.RelativePath)).ToHashSet();
        }

        // Its own element, or one that no Content of the Game has any more
        private static bool CanBeLinkedAgain(ContentFile file, List<Content> contents)
        {
            return contents.Any(content => content.ContentFileId == file.Id) ||
                   (contents.Any(content => content.GameId == file.GameId) && file.Contents.Value.Empty());
        }

        private static string GetOwner(ContentFile file)
        {
            return file.Game?.Value?.Title ?? "another game";
        }
    }
}
