using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Download;
using NzbDrone.Core.History;
using NzbDrone.Core.MediaFiles.Commands;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Platforms;

namespace NzbDrone.Core.MediaFiles.ContentImport
{
    public interface IImportApprovedContents
    {
        List<ImportResult> Import(List<ImportDecision> decisions, bool newDownload, DownloadClientItem downloadClientItem = null, ImportMode importMode = ImportMode.Auto);
    }

    public class ImportApprovedContents : IImportApprovedContents
    {
        private readonly IUpgradeMediaFiles _contentFileUpgrader;
        private readonly IMediaFileService _mediaFileService;
        private readonly ILibraryElementService _libraryElementService;
        private readonly IPlatformPathService _platformPathService;
        private readonly IDiskProvider _diskProvider;
        private readonly IHistoryService _historyService;
        private readonly IEventAggregator _eventAggregator;
        private readonly IManageCommandQueue _commandQueueManager;
        private readonly Logger _logger;

        public ImportApprovedContents(IUpgradeMediaFiles contentFileUpgrader,
                                      IMediaFileService mediaFileService,
                                      ILibraryElementService libraryElementService,
                                      IPlatformPathService platformPathService,
                                      IDiskProvider diskProvider,
                                      IHistoryService historyService,
                                      IEventAggregator eventAggregator,
                                      IManageCommandQueue commandQueueManager,
                                      Logger logger)
        {
            _contentFileUpgrader = contentFileUpgrader;
            _mediaFileService = mediaFileService;
            _libraryElementService = libraryElementService;
            _platformPathService = platformPathService;
            _diskProvider = diskProvider;
            _historyService = historyService;
            _eventAggregator = eventAggregator;
            _commandQueueManager = commandQueueManager;
            _logger = logger;
        }

        public List<ImportResult> Import(List<ImportDecision> decisions, bool newDownload, DownloadClientItem downloadClientItem = null, ImportMode importMode = ImportMode.Auto)
        {
            var qualifiedImports = decisions.Where(decision => decision.Approved).ToList();

            var importResults = new List<ImportResult>();

            foreach (var importDecision in qualifiedImports.OrderBy(e => e.LocalContent.Contents.Select(content => content.ContentNumber).MinOrDefault())
                                                           .ThenByDescending(e => e.LocalContent.Size))
            {
                var localContent = importDecision.LocalContent;
                var oldFiles = new List<DeletedContentFile>();

                try
                {
                    // check if already imported
                    if (importResults.SelectMany(r => r.ImportDecision.LocalContent.Contents)
                                         .Select(e => e.Id)
                                         .Intersect(localContent.Contents.Select(e => e.Id))
                                         .Any())
                    {
                        importResults.Add(new ImportResult(importDecision, "Content has already been imported"));
                        continue;
                    }

                    var refusal = FindRefusal(localContent, newDownload);

                    if (refusal != null)
                    {
                        _logger.Warn("Couldn't import content {0}: {1}", localContent, refusal);
                        importResults.Add(new ImportResult(importDecision, refusal));
                        continue;
                    }

                    var contentFile = localContent.ToContentFile();
                    contentFile.Size = _diskProvider.GetElementSize(localContent.Path);

                    if (downloadClientItem?.DownloadId.IsNotNullOrWhiteSpace() == true)
                    {
                        var grabHistory = _historyService.FindByDownloadId(downloadClientItem.DownloadId)
                            .OrderByDescending(h => h.Date)
                            .FirstOrDefault(h => h.EventType == ContentHistoryEventType.Grabbed);

                        if (Enum.TryParse(grabHistory?.Data.GetValueOrDefault("indexerFlags"), true, out IndexerFlags flags))
                        {
                            contentFile.IndexerFlags = flags;
                        }
                    }

                    bool copyOnly;
                    switch (importMode)
                    {
                        default:
                        case ImportMode.Auto:
                            copyOnly = downloadClientItem is { CanMoveFiles: false };
                            break;
                        case ImportMode.Move:
                            copyOnly = false;
                            break;
                        case ImportMode.Copy:
                            copyOnly = true;
                            break;
                    }

                    if (newDownload)
                    {
                        if (downloadClientItem is { OutputPath.IsEmpty: false })
                        {
                            var outputDirectory = downloadClientItem.OutputPath.Directory.ToString();

                            if (outputDirectory.IsParentPath(localContent.Path))
                            {
                                contentFile.OriginalFilePath = outputDirectory.GetRelativePath(localContent.Path);
                            }
                        }

                        oldFiles = _contentFileUpgrader.UpgradeContentFile(contentFile, localContent, copyOnly).OldFiles;
                    }
                    else
                    {
                        contentFile.RelativePath = _platformPathService.GetRelativePath(contentFile.PlatformId, contentFile.Path);

                        // Delete existing files from the DB mapped to this path: FindRefusal has checked that no other game has it
                        var key = ElementName.GetKey(contentFile.RelativePath);
                        var previousFiles = _mediaFileService.GetFilesByPlatform(contentFile.PlatformId)
                            .Where(f => f.RelativePath.IsNotNullOrWhiteSpace() && ElementName.GetKey(f.RelativePath) == key)
                            .ToList();

                        foreach (var previousFile in previousFiles)
                        {
                            // The names on disk do not give back the criteria of the release that brought the file
                            contentFile.Criteria ??= previousFile.Criteria;

                            _mediaFileService.Delete(previousFile, DeleteMediaFileReason.ManualOverride);
                        }
                    }

                    contentFile = _mediaFileService.Add(contentFile);
                    importResults.Add(new ImportResult(importDecision, contentFile));

                    _eventAggregator.PublishEvent(new ContentImportedEvent(localContent, contentFile, oldFiles, newDownload, downloadClientItem));
                }
                catch (PlatformFolderException e)
                {
                    _logger.Warn(e, "Couldn't import content " + localContent);
                    _eventAggregator.PublishEvent(new ContentImportFailedEvent(e, localContent, newDownload, downloadClientItem));

                    importResults.Add(new ImportResult(importDecision, "Failed to import content", e.Message));
                }
                catch (DestinationAlreadyExistsException e)
                {
                    _logger.Warn(e, "Couldn't import content " + localContent);
                    importResults.Add(new ImportResult(importDecision, "Failed to import content", e.Message));

                    _commandQueueManager.Push(new RescanGameCommand(localContent.Game.Id));
                }
                catch (RecycleBinException e)
                {
                    _logger.Warn(e, "Couldn't import content " + localContent);
                    _eventAggregator.PublishEvent(new ContentImportFailedEvent(e, localContent, newDownload, downloadClientItem));

                    importResults.Add(new ImportResult(importDecision, "Failed to import content, unable to move existing file to the Recycle Bin."));
                }
                catch (UnauthorizedAccessException e)
                {
                    _logger.Warn(e, "Couldn't import content " + localContent);
                    _eventAggregator.PublishEvent(new ContentImportFailedEvent(e, localContent, newDownload, downloadClientItem));

                    importResults.Add(new ImportResult(importDecision, "Failed to import content due to permission issues.", e.Message));
                }
                catch (Exception e)
                {
                    _logger.Warn(e, "Couldn't import content " + localContent);
                    importResults.Add(new ImportResult(importDecision, "Failed to import content", e.Message));
                }
            }

            // Adding all the rejected decisions
            importResults.AddRange(decisions.Where(c => !c.Approved)
                                            .Select(d => new ImportResult(d, d.Rejections.Select(r => r.Message).ToArray())));

            return importResults;
        }

        private string FindRefusal(LocalContent localContent, bool newDownload)
        {
            // Moving it would take the element of another game, or the only copy of this one
            if (newDownload && _platformPathService.FindByElementPath(localContent.Path) is { } folder)
            {
                return $"It is already in the folder of {folder.PlatformName}, it is not a download";
            }

            return newDownload ? null : _libraryElementService.FindLinkRefusal(localContent.Path, localContent.Contents);
        }
    }
}
