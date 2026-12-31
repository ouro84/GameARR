using System.Linq;
using NzbDrone.Common.Disk;
using NzbDrone.Core.Platforms;
using NzbDrone.Core.RootFolders;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Download
{
    public interface IDownloadRemovalService
    {
        void Remove(IDownloadClient downloadClient, DownloadClientItem item);
        bool IsInLibrary(OsPath path);
    }

    // The only place that asks a download client to delete a download with its data. The client, or
    // GameARR for some clients, deletes everything under the output path: it must not be the library.
    public class DownloadRemovalService : IDownloadRemovalService
    {
        private readonly IGameService _gameService;
        private readonly IRootFolderService _rootFolderService;
        private readonly IPlatformFolderService _platformFolderService;

        public DownloadRemovalService(IGameService gameService, IRootFolderService rootFolderService, IPlatformFolderService platformFolderService)
        {
            _gameService = gameService;
            _rootFolderService = rootFolderService;
            _platformFolderService = platformFolderService;
        }

        public void Remove(IDownloadClient downloadClient, DownloadClientItem item)
        {
            if (IsInLibrary(item.OutputPath))
            {
                throw new DownloadInLibraryException("'{0}' was not removed from the download client: its folder [{1}] is in the library, and would be deleted", item.Title, item.OutputPath);
            }

            downloadClient.RemoveItem(item, true);
        }

        // A download next to the games, in a root folder, is not part of the library. Everything in the
        // folder of a Platform is.
        public bool IsInLibrary(OsPath path)
        {
            if (path.IsEmpty)
            {
                return false;
            }

            return _platformFolderService.FindOverlap(path.FullPath) != null ||
                   _rootFolderService.All().Any(rootFolder => path.Contains(new OsPath(rootFolder.Path))) ||
                   _gameService.GetAllGamePaths().Values
                       .Select(gamePath => new OsPath(gamePath))
                       .Any(gamePath => path.Contains(gamePath) || gamePath.Contains(path));
        }
    }
}
