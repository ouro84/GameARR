using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Platforms;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.MediaFiles
{
    public interface IAbandonedElementService
    {
        void Recover(Game game);
    }

    // Reads what an interruption, as a power cut, left in the temporary folders of
    // DiskElementTransferService. What may be the only copy of a game is never deleted.
    public class AbandonedElementService : IAbandonedElementService
    {
        private readonly IDiskProvider _diskProvider;
        private readonly IMediaFileService _mediaFileService;
        private readonly IDiskElementTransferService _transferService;
        private readonly IPlatformPathService _platformPathService;
        private readonly Logger _logger;

        public AbandonedElementService(IDiskProvider diskProvider,
                                       IMediaFileService mediaFileService,
                                       IDiskElementTransferService transferService,
                                       IPlatformPathService platformPathService,
                                       Logger logger)
        {
            _diskProvider = diskProvider;
            _mediaFileService = mediaFileService;
            _transferService = transferService;
            _platformPathService = platformPathService;
            _logger = logger;
        }

        public void Recover(Game game)
        {
            var linkedPaths = _mediaFileService.GetFilesByGame(game.Id).Select(f => _platformPathService.GetPath(game, f)).ToList();

            foreach (var folder in FindTemporaryFolders(game.Path, linkedPaths).ToList())
            {
                // An import may be running at the same time
                if (_transferService.IsInUse(folder))
                {
                    continue;
                }

                try
                {
                    Recover(folder, linkedPaths);
                }
                catch (Exception ex)
                {
                    _logger.Warn(ex, "Unable to clean up what an interrupted import left in [{0}]", folder);
                }
            }
        }

        private void Recover(string folder, List<string> linkedPaths)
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
                if (elements.Count == 1 && linkedPaths.Any(linkedPath => linkedPath.PathEquals(path)) && !_diskProvider.ElementExists(path))
                {
                    _transferService.PutBack(elements.Single(), path);
                    return;
                }
            }

            _logger.Warn("An interrupted import left a game in [{0}]. It may be its only copy: move it out of this folder, or delete it", folder);
        }

        private IEnumerable<string> FindTemporaryFolders(string folder, List<string> linkedPaths)
        {
            foreach (var path in _diskProvider.GetDirectories(folder).ToList())
            {
                if (DiskElementTransferService.IsTemporaryFolder(Path.GetFileName(path)))
                {
                    yield return path;
                }
                else if (!linkedPaths.Any(linkedPath => linkedPath.PathEquals(path)))
                {
                    foreach (var temporaryFolder in FindTemporaryFolders(path, linkedPaths))
                    {
                        yield return temporaryFolder;
                    }
                }
            }
        }
    }
}
