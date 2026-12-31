using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.MediaFiles.ContentImport;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles
{
    public interface IUpgradeMediaFiles
    {
        ContentFileMoveResult UpgradeContentFile(ContentFile contentFile, LocalContent localContent, bool copyOnly = false);
    }

    public class UpgradeMediaFileService : IUpgradeMediaFiles
    {
        private readonly IRecycleBinProvider _recycleBinProvider;
        private readonly IMediaFileService _mediaFileService;
        private readonly IMoveContentFiles _contentFileMover;
        private readonly IDiskProvider _diskProvider;
        private readonly Logger _logger;

        public UpgradeMediaFileService(IRecycleBinProvider recycleBinProvider,
                                       IMediaFileService mediaFileService,
                                       IMoveContentFiles contentFileMover,
                                       IDiskProvider diskProvider,
                                       Logger logger)
        {
            _recycleBinProvider = recycleBinProvider;
            _mediaFileService = mediaFileService;
            _contentFileMover = contentFileMover;
            _diskProvider = diskProvider;
            _logger = logger;
        }

        public ContentFileMoveResult UpgradeContentFile(ContentFile contentFile, LocalContent localContent, bool copyOnly = false)
        {
            var moveFileResult = new ContentFileMoveResult();
            var existingFiles = localContent.Contents
                                            .Where(e => e.ContentFileId > 0)
                                            .Select(e => e.ContentFile.Value)
                                            .Where(e => e != null)
                                            .GroupBy(e => e.Id)
                                            .ToList();

            var rootFolder = _diskProvider.GetParentFolder(localContent.Game.Path);

            // If there are existing content files and the root folder is missing, throw, so the old file isn't left behind during the import process.
            if (existingFiles.Any() && !_diskProvider.FolderExists(rootFolder))
            {
                throw new RootFolderNotFoundException($"Root folder '{rootFolder}' was not found.");
            }

            EnsureNoFolderIsReplaced(contentFile, localContent, existingFiles.Select(e => e.First()));

            foreach (var existingFile in existingFiles)
            {
                var file = existingFile.First();
                var contentFilePath = Path.Combine(localContent.Game.Path, file.RelativePath);
                var subfolder = rootFolder.GetRelativePath(_diskProvider.GetParentFolder(contentFilePath));
                string recycleBinPath = null;

                if (_diskProvider.FileExists(contentFilePath))
                {
                    _logger.Debug("Removing existing content file: {0}", file);
                    recycleBinPath = _recycleBinProvider.DeleteFile(contentFilePath, subfolder);
                }
                else
                {
                    _logger.Warn("Existing content file missing from disk: {0}", contentFilePath);
                }

                moveFileResult.OldFiles.Add(new DeletedContentFile(file, recycleBinPath));
                _mediaFileService.Delete(file, DeleteMediaFileReason.Upgrade);
            }

            localContent.OldFiles = moveFileResult.OldFiles;

            if (copyOnly)
            {
                moveFileResult.ContentFile = _contentFileMover.CopyContentFile(contentFile, localContent);
            }
            else
            {
                moveFileResult.ContentFile = _contentFileMover.MoveContentFile(contentFile, localContent);
            }

            return moveFileResult;
        }

        // The old game is deleted before the new one is in place, which a folder cannot afford
        private void EnsureNoFolderIsReplaced(ContentFile contentFile, LocalContent localContent, IEnumerable<ContentFile> existingFiles)
        {
            foreach (var existingFile in existingFiles.Where(e => e.IsFolder || contentFile.IsFolder))
            {
                var path = Path.Combine(localContent.Game.Path, existingFile.RelativePath);

                if (_diskProvider.ElementExists(path))
                {
                    throw new NotSupportedException($"Replacing a game stored in a folder is not supported yet, delete '{path}' first");
                }
            }
        }
    }
}
