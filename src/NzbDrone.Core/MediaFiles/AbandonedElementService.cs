using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Platforms;

namespace NzbDrone.Core.MediaFiles
{
    public interface IAbandonedElementService
    {
        void Recover(PlatformFolder folder);
    }

    // Reads what an interruption, as a power cut, left in the temporary folders of
    // DiskElementTransferService. What may be the only copy of a game is never deleted.
    public class AbandonedElementService : IAbandonedElementService
    {
        private readonly IDiskProvider _diskProvider;
        private readonly IMediaFileService _mediaFileService;
        private readonly IDiskElementTransferService _transferService;
        private readonly Logger _logger;

        public AbandonedElementService(IDiskProvider diskProvider,
                                       IMediaFileService mediaFileService,
                                       IDiskElementTransferService transferService,
                                       Logger logger)
        {
            _diskProvider = diskProvider;
            _mediaFileService = mediaFileService;
            _transferService = transferService;
            _logger = logger;
        }

        // The temporary folders are next to the elements of all the Games of the Platform
        public void Recover(PlatformFolder platformFolder)
        {
            var temporaryFolders = _diskProvider.GetDirectories(platformFolder.Path)
                .Where(path => DiskElementTransferService.IsTemporaryFolder(Path.GetFileName(path)))
                .ToList();

            if (temporaryFolders.Empty())
            {
                return;
            }

            var linkedNames = _mediaFileService.GetFilesByPlatform(platformFolder.PlatformId)
                .Where(f => ElementName.IsValid(f.RelativePath))
                .Select(f => ElementName.GetKey(f.RelativePath))
                .ToHashSet();

            foreach (var folder in temporaryFolders)
            {
                // An import may be running at the same time
                if (_transferService.IsInUse(folder))
                {
                    continue;
                }

                try
                {
                    Recover(folder, linkedNames);
                }
                catch (Exception ex)
                {
                    _logger.Warn(ex, "Unable to clean up what an interrupted import left in [{0}]", folder);
                }
            }
        }

        private void Recover(string folder, HashSet<string> linkedNames)
        {
            if (_diskProvider.FolderEmpty(folder))
            {
                _diskProvider.DeleteFolder(folder, false);
                return;
            }

            var name = Path.GetFileName(folder);

            if (name.StartsWith(DiskElementTransferService.DeletingPrefix))
            {
                _logger.Info("Finishing the deletion of a game that was interrupted: {0}", folder);
                _diskProvider.DeleteFolder(folder, true);
                return;
            }

            if (name.StartsWith(DiskElementTransferService.CopyingPrefix))
            {
                _logger.Warn("An interrupted import left a copy that may not be complete in [{0}]. Its download was not touched: import it again, or delete this folder", folder);
                return;
            }

            if (name.StartsWith(DiskElementTransferService.ReplacedPrefix))
            {
                var elements = _diskProvider.GetFiles(folder, false).Concat(_diskProvider.GetDirectories(folder)).ToList();
                var path = Path.Combine(folder.GetParentPath(), Path.GetFileName(elements.First()));

                // Still linked: the replacement or the deletion was not confirmed
                if (elements.Count == 1 && linkedNames.Contains(ElementName.GetKey(Path.GetFileName(path))) && !_diskProvider.ElementExists(path))
                {
                    _transferService.PutBack(elements.Single(), path);
                    return;
                }
            }

            _logger.Warn("An interrupted import left a game in [{0}]. It may be its only copy: move it out of this folder, or delete it", folder);
        }
    }
}
