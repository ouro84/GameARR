using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.MediaFiles.ContentImport;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Platforms;
using NzbDrone.Core.Tv;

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
        private readonly IDiskElementService _diskElementService;
        private readonly IPlatformPathService _platformPathService;
        private readonly Logger _logger;

        public UpgradeMediaFileService(IRecycleBinProvider recycleBinProvider,
                                       IMediaFileService mediaFileService,
                                       IMoveContentFiles contentFileMover,
                                       IDiskProvider diskProvider,
                                       IDiskElementService diskElementService,
                                       IPlatformPathService platformPathService,
                                       Logger logger)
        {
            _recycleBinProvider = recycleBinProvider;
            _mediaFileService = mediaFileService;
            _contentFileMover = contentFileMover;
            _diskProvider = diskProvider;
            _diskElementService = diskElementService;
            _platformPathService = platformPathService;
            _logger = logger;
        }

        public ContentFileMoveResult UpgradeContentFile(ContentFile contentFile, LocalContent localContent, bool copyOnly = false)
        {
            var moveFileResult = new ContentFileMoveResult();
            var existingFiles = localContent.Contents
                                            .Where(e => e.ContentFileId > 0)
                                            .Select(e => e.ContentFile.Value)
                                            .Where(e => e != null)
                                            .DistinctBy(e => e.Id)
                                            .ToList();

            var rootFolder = _diskProvider.GetParentFolder(localContent.Game.Path);

            // If there are existing content files and the root folder is missing, throw, so the old file isn't left behind during the import process.
            if (existingFiles.Any() && !_diskProvider.FolderExists(rootFolder))
            {
                throw new RootFolderNotFoundException($"Root folder '{rootFolder}' was not found.");
            }

            localContent.OldFiles = moveFileResult.OldFiles;

            if (existingFiles.Empty())
            {
                moveFileResult.ContentFile = Transfer(contentFile, localContent, copyOnly, null);

                return moveFileResult;
            }

            var replacement = new Replacement(this, localContent.Game, existingFiles, moveFileResult.OldFiles);

            try
            {
                moveFileResult.ContentFile = Transfer(contentFile, localContent, copyOnly, replacement);
            }
            catch
            {
                replacement.PutBack();

                throw;
            }

            replacement.Finish();

            return moveFileResult;
        }

        private ContentFile Transfer(ContentFile contentFile, LocalContent localContent, bool copyOnly, IElementReplacement replacement)
        {
            return copyOnly
                ? _contentFileMover.CopyContentFile(contentFile, localContent, replacement)
                : _contentFileMover.MoveContentFile(contentFile, localContent, replacement);
        }

        private class Replacement : IElementReplacement
        {
            private readonly UpgradeMediaFileService _service;
            private readonly Game _game;
            private readonly List<ContentFile> _existingFiles;
            private readonly List<DeletedContentFile> _oldFiles;
            private readonly List<RemovedElement> _removedElements = [];

            private bool _isConfirmed;

            public Replacement(UpgradeMediaFileService service, Game game, List<ContentFile> existingFiles, List<DeletedContentFile> oldFiles)
            {
                _service = service;
                _game = game;
                _existingFiles = existingFiles;
                _oldFiles = oldFiles;

                foreach (var file in existingFiles)
                {
                    file.Game = game;

                    if (!service._diskElementService.CanRemove(file, out var refusal))
                    {
                        throw new InvalidOperationException($"'{file.RelativePath}' is not replaced: {refusal}");
                    }
                }

                Paths = existingFiles.Where(Exists).Select(GetPath).ToList();
            }

            public IReadOnlyCollection<string> Paths { get; }

            public void Remove()
            {
                foreach (var file in _existingFiles.Skip(_oldFiles.Count).ToList())
                {
                    RemovedElement element = null;

                    if (Exists(file))
                    {
                        var path = GetPath(file);
                        var rootFolder = _service._diskProvider.GetParentFolder(_game.Path);
                        var subfolder = rootFolder.GetRelativePath(_service._diskProvider.GetParentFolder(path));

                        _service._logger.Debug("Removing existing content file: {0}", file);
                        element = _service._recycleBinProvider.Remove(path, subfolder);
                        _removedElements.Add(element);
                    }
                    else
                    {
                        _service._logger.Warn("Existing content file missing from disk: {0}", GetPath(file));
                    }

                    _oldFiles.Add(new DeletedContentFile(file, element?.RecycleBinPath));
                }
            }

            public void Confirm()
            {
                foreach (var file in _existingFiles)
                {
                    _service._mediaFileService.Delete(file, DeleteMediaFileReason.Upgrade);
                }

                _isConfirmed = true;
            }

            public void PutBack()
            {
                if (_isConfirmed)
                {
                    Finish();

                    return;
                }

                foreach (var element in _removedElements)
                {
                    _service._recycleBinProvider.PutBack(element);
                }
            }

            public void Finish()
            {
                foreach (var element in _removedElements)
                {
                    _service._recycleBinProvider.Forget(element);
                }
            }

            private string GetPath(ContentFile file)
            {
                return _service._platformPathService.GetPath(_game, file);
            }

            private bool Exists(ContentFile file)
            {
                return _service._diskProvider.ElementExists(GetPath(file), file.IsFolder);
            }
        }
    }
}
