using System;
using System.IO;
using System.Linq;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.MediaFiles.Commands;
using NzbDrone.Core.MediaFiles.ContentImport;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Platforms;

namespace NzbDrone.Core.MediaFiles
{
    public interface IRecycleBinProvider
    {
        string Delete(string path);
        RemovedElement Remove(string path);
        bool PutBack(RemovedElement element);
        void Forget(RemovedElement element);
        void Empty();
        void Cleanup();
    }

    // Takes a file or a whole folder in one piece: what is in the recycling bin can always be put back
    public class RecycleBinProvider : IExecute<CleanUpRecycleBinCommand>, IRecycleBinProvider
    {
        private readonly IDiskElementTransferService _transferService;
        private readonly IDiskProvider _diskProvider;
        private readonly IConfigService _configService;
        private readonly IPlatformFolderService _platformFolderService;
        private readonly IPlatformPathService _platformPathService;
        private readonly Logger _logger;

        public RecycleBinProvider(IDiskElementTransferService transferService,
                                  IDiskProvider diskProvider,
                                  IConfigService configService,
                                  IPlatformFolderService platformFolderService,
                                  IPlatformPathService platformPathService,
                                  Logger logger)
        {
            _transferService = transferService;
            _diskProvider = diskProvider;
            _configService = configService;
            _platformFolderService = platformFolderService;
            _platformPathService = platformPathService;
            _logger = logger;
        }

        public string Delete(string path)
        {
            var element = Remove(path);

            Forget(element);

            return element.RecycleBinPath;
        }

        // Frees the path. Without a recycling bin, nothing is deleted before Forget.
        public RemovedElement Remove(string path)
        {
            path = path.GetCleanPath();

            var platformFolder = _platformFolderService.FindHeldBy(path);

            if (platformFolder != null)
            {
                _logger.Error("'{0}' was not deleted: it holds the folder of {1}, '{2}'", path, platformFolder.PlatformName, platformFolder.Path);
                throw new RecycleBinException($"Unable to delete '{path}': it holds the folder of {platformFolder.PlatformName}, '{platformFolder.Path}'");
            }

            var recyclingBin = _configService.RecycleBin;

            if (string.IsNullOrWhiteSpace(recyclingBin))
            {
                _logger.Info("Recycling Bin has not been configured, will be deleted permanently: {0}", path);

                return new RemovedElement(path, null, _transferService.SetAside(path));
            }

            _logger.Debug("Attempting to send '{0}' to recycling bin", path);

            if (path.PathEquals(recyclingBin) || path.IsParentPath(recyclingBin))
            {
                throw new RecycleBinException($"Unable to move '{path}' to the recycling bin that it holds: '{recyclingBin}'");
            }

            if (OverlapsPlatformFolder(recyclingBin))
            {
                throw new RecycleBinException($"Unable to move '{path}' to the recycling bin '{recyclingBin}': it overlaps the folder of a platform");
            }

            // One folder for each element: its date is the one of the element, and the bin is cleaned up by date
            var platformKey = _platformPathService.FindByElementPath(path)?.PlatformKey;
            var folderName = $"{platformKey} {DateTime.UtcNow:yyyy-MM-dd HH-mm-ss}".TrimStart();
            var destinationFolder = GetFreeFolder(Path.Combine(recyclingBin, folderName));

            try
            {
                _logger.Debug("Creating folder {0}", destinationFolder);
                _diskProvider.CreateFolder(destinationFolder);
            }
            catch (IOException e)
            {
                _logger.Error(e, "Unable to create the folder '{0}' in the recycling bin for '{1}'", destinationFolder, path);
                throw new RecycleBinException($"Unable to create the folder '{destinationFolder}' in the recycling bin for '{path}'", e);
            }

            var destination = Path.Combine(destinationFolder, Path.GetFileName(path));

            try
            {
                _logger.Debug("Moving '{0}' to '{1}'", path, destination);
                Move(path, destination);
            }
            catch (IOException e)
            {
                DeleteEmptyFolder(destinationFolder);
                _logger.Error(e, "Unable to move '{0}' to the recycling bin: '{1}'", path, destination);
                throw new RecycleBinException($"Unable to move '{path}' to the recycling bin: '{destination}'", e);
            }
            catch
            {
                DeleteEmptyFolder(destinationFolder);

                throw;
            }

            SetRecycledDate(destinationFolder);

            _logger.Debug("'{0}' has been moved to the recycling bin: {1}", path, destination);

            return new RemovedElement(path, destination, null);
        }

        public bool PutBack(RemovedElement element)
        {
            if (element.AsidePath != null)
            {
                return _transferService.PutBack(element.AsidePath, element.OriginalPath);
            }

            try
            {
                _transferService.Transfer(element.RecycleBinPath, element.OriginalPath, TransferMode.Move);
                DeleteEmptyFolder(element.RecycleBinPath.GetParentPath());
                _logger.Warn("The game was put back from the recycling bin: {0}", element.OriginalPath);

                return true;
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "The game could not be put back to [{0}], it is in the recycling bin: [{1}]", element.OriginalPath, element.RecycleBinPath);

                return false;
            }
        }

        public void Forget(RemovedElement element)
        {
            if (element.AsidePath != null)
            {
                _transferService.DeleteAside(element.AsidePath);
            }
        }

        public void Empty()
        {
            if (string.IsNullOrWhiteSpace(_configService.RecycleBin))
            {
                _logger.Info("Recycle Bin has not been configured, cannot empty.");
                return;
            }

            if (OverlapsPlatformFolder(_configService.RecycleBin))
            {
                return;
            }

            _logger.Info("Removing all items from the recycling bin");

            foreach (var folder in _diskProvider.GetDirectories(_configService.RecycleBin))
            {
                _diskProvider.DeleteFolder(folder, true);
            }

            foreach (var file in _diskProvider.GetFiles(_configService.RecycleBin, false))
            {
                _diskProvider.DeleteFile(file);
            }

            _logger.Debug("Recycling Bin has been emptied.");
        }

        public void Cleanup()
        {
            if (string.IsNullOrWhiteSpace(_configService.RecycleBin))
            {
                _logger.Info("Recycle Bin has not been configured, cannot cleanup.");
                return;
            }

            var cleanupDays = _configService.RecycleBinCleanupDays;

            if (cleanupDays == 0)
            {
                _logger.Info("Automatic cleanup of Recycle Bin is disabled");
                return;
            }

            if (OverlapsPlatformFolder(_configService.RecycleBin))
            {
                return;
            }

            _logger.Info("Removing items older than {0} days from the recycling bin", cleanupDays);

            Cleanup(_configService.RecycleBin, DateTime.MinValue, DateTime.UtcNow.AddDays(-cleanupDays));

            _logger.Debug("Recycling Bin has been cleaned up.");
        }

        // The settings refuse it, but the database may already hold it: the games would be deleted
        private bool OverlapsPlatformFolder(string recyclingBin)
        {
            var overlap = _platformFolderService.FindOverlap(recyclingBin);

            if (overlap == null)
            {
                return false;
            }

            _logger.Error("The recycling bin '{0}' is not used, nothing is deleted from it: it is {1} {2}, '{3}'", recyclingBin, overlap.Relationship, overlap.Name, overlap.Path);

            return true;
        }

        // The files of a game keep their own dates, the date of the folder made for it tells when it was recycled:
        // nothing is older than the folders that hold it
        private void Cleanup(string folder, DateTime recycledDate, DateTime expirationDate)
        {
            foreach (var file in _diskProvider.GetFiles(folder, false).ToList())
            {
                if (recycledDate > expirationDate || _diskProvider.FileGetLastWrite(file) > expirationDate)
                {
                    _logger.Debug("File hasn't expired yet, skipping: {0}", file);
                    continue;
                }

                _logger.Debug("File expired, deleting: {0}", file);
                _diskProvider.DeleteFile(file);
            }

            foreach (var subfolder in _diskProvider.GetDirectories(folder).ToList())
            {
                var info = new DirectoryInfo(subfolder);
                var date = info.LastWriteTimeUtc > recycledDate ? info.LastWriteTimeUtc : recycledDate;

                // What a link points to is not in the recycling bin
                if (info.LinkTarget == null)
                {
                    Cleanup(subfolder, date, expirationDate);
                }

                if (date <= expirationDate && (info.LinkTarget != null || _diskProvider.FolderEmpty(subfolder)))
                {
                    _logger.Debug("Folder expired, deleting: {0}", subfolder);
                    _diskProvider.DeleteFolder(subfolder, false);
                }
            }
        }

        private void Move(string path, string destination)
        {
            if (_transferService.TryRename(path, destination))
            {
                return;
            }

            // Another disk: the copy takes time, and a game that is running must not be half deleted
            var asidePath = _transferService.SetAside(path);

            try
            {
                _transferService.Transfer(asidePath, destination, TransferMode.Copy);
            }
            catch
            {
                _transferService.PutBack(asidePath, path);

                throw;
            }

            _transferService.DeleteAside(asidePath);
        }

        private string GetFreeFolder(string folder)
        {
            var freeFolder = folder;
            var index = 1;

            while (_diskProvider.FileExists(freeFolder) || _diskProvider.FolderExists(freeFolder))
            {
                index++;
                freeFolder = $"{folder}_{index}";
            }

            return freeFolder;
        }

        private void DeleteEmptyFolder(string folder)
        {
            try
            {
                if (_diskProvider.FolderEmpty(folder))
                {
                    _diskProvider.DeleteFolder(folder, false);
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                _logger.Warn(ex, "Unable to delete an empty folder of the recycling bin: {0}", folder);
            }
        }

        // Not the date of the element: a file may be a hard link to the one that a torrent client is seeding
        private void SetRecycledDate(string folder)
        {
            try
            {
                _logger.Trace("Setting last write time for: {0}", folder);
                _diskProvider.FolderSetLastWriteTime(folder, DateTime.UtcNow);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Swallow any IOException that may be thrown due to "Invalid parameter"
                _logger.Warn(ex, "Failed to set last write time for: {0}", folder);
            }
        }

        public void Execute(CleanUpRecycleBinCommand message)
        {
            Cleanup();
        }
    }
}
