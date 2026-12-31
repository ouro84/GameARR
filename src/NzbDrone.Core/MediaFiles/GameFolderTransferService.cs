using System;
using System.IO;
using NLog;
using NzbDrone.Common.Crypto;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;

namespace NzbDrone.Core.MediaFiles
{
    public interface IGameFolderTransferService
    {
        void Transfer(string sourcePath, string destinationPath, TransferMode mode);
    }

    // Moves or copies the whole folder of a game. The folder appears under its final name once it is
    // complete, and the source is deleted only after that.
    public class GameFolderTransferService : IGameFolderTransferService
    {
        // A disk scan skips the folders whose name starts with a period
        private const string TemporaryPrefix = ".importing-";

        private readonly IDiskProvider _diskProvider;
        private readonly IDiskTransferService _diskTransferService;
        private readonly Logger _logger;

        public GameFolderTransferService(IDiskProvider diskProvider, IDiskTransferService diskTransferService, Logger logger)
        {
            _diskProvider = diskProvider;
            _diskTransferService = diskTransferService;
            _logger = logger;
        }

        public void Transfer(string sourcePath, string destinationPath, TransferMode mode)
        {
            if (_diskProvider.FolderExists(destinationPath) || _diskProvider.FileExists(destinationPath))
            {
                throw new DestinationAlreadyExistsException($"Destination {destinationPath} already exists.");
            }

            if (sourcePath.IsParentPath(destinationPath))
            {
                throw new IOException($"Destination cannot be a child of the source [{sourcePath}] => [{destinationPath}]");
            }

            _logger.Debug("{0} folder [{1}] > [{2}]", mode, sourcePath, destinationPath);

            if (mode == TransferMode.Move && TryMove(sourcePath, destinationPath))
            {
                return;
            }

            CopyThenRename(sourcePath, destinationPath, mode == TransferMode.Move ? TransferMode.Copy : mode);

            if (mode == TransferMode.Move)
            {
                DeleteSource(sourcePath, destinationPath);
            }
        }

        private bool TryMove(string sourcePath, string destinationPath)
        {
            try
            {
                _diskProvider.MoveFolder(sourcePath, destinationPath);

                return true;
            }
            catch (IOException ex) when (_diskProvider.FolderExists(sourcePath) && !_diskProvider.FolderExists(destinationPath))
            {
                // As between two disks
                _logger.Debug(ex, "Unable to rename folder [{0}], copying it to [{1}]", sourcePath, destinationPath);

                return false;
            }
        }

        private void CopyThenRename(string sourcePath, string destinationPath, TransferMode mode)
        {
            var name = HashConverter.GetHash(Path.GetFileName(destinationPath)).ToHexString()[..16];
            var temporaryPath = Path.Combine(destinationPath.GetParentPath(), TemporaryPrefix + name);

            try
            {
                if (_diskProvider.FolderExists(temporaryPath))
                {
                    // Left by an import that was cut short: its source was still in place at that time
                    _logger.Warn("Deleting an unfinished copy: {0}", temporaryPath);
                    _diskProvider.DeleteFolder(temporaryPath, true);
                }

                CopyFolder(sourcePath, temporaryPath, mode);
                _diskProvider.MoveFolder(temporaryPath, destinationPath);
            }
            catch
            {
                DeleteTemporaryFolder(temporaryPath);

                throw;
            }
        }

        // Every file has to be there: unlike DiskTransferService.TransferFolder, no name is skipped
        private void CopyFolder(string sourcePath, string targetPath, TransferMode mode)
        {
            _diskProvider.CreateFolder(targetPath);

            foreach (var file in _diskProvider.GetFileInfos(sourcePath))
            {
                _diskTransferService.TransferFile(file.FullName, Path.Combine(targetPath, file.Name), mode);
            }

            foreach (var folder in _diskProvider.GetDirectoryInfos(sourcePath))
            {
                CopyFolder(folder.FullName, Path.Combine(targetPath, folder.Name), mode);
            }
        }

        private void DeleteTemporaryFolder(string temporaryPath)
        {
            try
            {
                if (_diskProvider.FolderExists(temporaryPath))
                {
                    _diskProvider.DeleteFolder(temporaryPath, true);
                }
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Unable to delete the unfinished copy: {0}", temporaryPath);
            }
        }

        private void DeleteSource(string sourcePath, string destinationPath)
        {
            try
            {
                _diskProvider.DeleteFolder(sourcePath, true);
            }
            catch (Exception ex)
            {
                _logger.Warn(ex, "[{0}] was copied to [{1}], but the source folder could not be deleted", sourcePath, destinationPath);
            }
        }
    }
}
