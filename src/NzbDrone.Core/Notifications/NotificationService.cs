using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Download;
using NzbDrone.Core.HealthCheck;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Platforms;
using NzbDrone.Core.ThingiProvider;
using NzbDrone.Core.Tv;
using NzbDrone.Core.Tv.Events;

namespace NzbDrone.Core.Notifications
{
    public class NotificationService
        : IHandle<ContentGrabbedEvent>,
          IHandle<ContentImportedEvent>,
          IHandle<DownloadCompletedEvent>,
          IHandle<UntrackedDownloadCompletedEvent>,
          IHandle<GameRenamedEvent>,
          IHandle<GameAddCompletedEvent>,
          IHandle<GameDeletedEvent>,
          IHandle<ContentFileDeletedEvent>,
          IHandle<HealthCheckFailedEvent>,
          IHandle<HealthCheckRestoredEvent>,
          IHandle<ManualInteractionRequiredEvent>
    {
        private readonly INotificationFactory _notificationFactory;
        private readonly INotificationStatusService _notificationStatusService;
        private readonly IPlatformPathService _platformPathService;
        private readonly IDiskElementService _diskElementService;
        private readonly Logger _logger;

        public NotificationService(INotificationFactory notificationFactory, INotificationStatusService notificationStatusService, IPlatformPathService platformPathService, IDiskElementService diskElementService, Logger logger)
        {
            _notificationFactory = notificationFactory;
            _notificationStatusService = notificationStatusService;
            _platformPathService = platformPathService;
            _diskElementService = diskElementService;
            _logger = logger;
        }

        // The folder that several elements have in common is the one of the Platform, which holds other games:
        // the first element is given instead, and the message holds the others
        private string GetDestinationPath(List<ContentFile> contentFiles)
        {
            return contentFiles.Select(_platformPathService.GetPath).FirstOrDefault();
        }

        private string GetMessage(Game game, List<Content> contents, ReleaseCriteria criteria)
        {
            var summary = criteria?.GetSummary();
            var suffix = summary.IsNullOrWhiteSpace() ? string.Empty : $" [{summary}]";

            if (contents.Empty())
            {
                return $"{game.Title}{suffix}";
            }

            if (contents.Select(e => e.PlatformId).Distinct().Count() > 1)
            {
                return $"{game.Title} - {PlatformIdsFormatter.Format(contents.Select(e => e.PlatformId))}{suffix}";
            }

            var contentNumbers = string.Concat(contents.Select(e => $"x{e.ContentNumber:00}"));

            var contentTitles = string.Join(" + ", contents.Select(e => e.Title));

            return $"{game.Title} - {contents.First().PlatformId}{contentNumbers} - {contentTitles}{suffix}";
        }

        private bool ShouldHandleGame(ProviderDefinition definition, Game game)
        {
            if (definition.Tags.Empty())
            {
                _logger.Debug("No tags set for this notification.");
                return true;
            }

            if (game == null)
            {
                _logger.Debug("{0} has tags but the game is unknown. Notification will not be sent", definition.Name);
                return false;
            }

            if (definition.Tags.Intersect(game.Tags).Any())
            {
                _logger.Debug("Notification and game have one or more intersecting tags.");
                return true;
            }

            _logger.Debug("{0} does not have any intersecting tags with {1}. Notification will not be sent.", definition.Name, game.Title);
            return false;
        }

        private bool ShouldHandleHealthFailure(HealthCheck.HealthCheck healthCheck, bool includeWarnings)
        {
            if (healthCheck.Type == HealthCheckResult.Error)
            {
                return true;
            }

            if (healthCheck.Type == HealthCheckResult.Warning && includeWarnings)
            {
                return true;
            }

            return false;
        }

        public void Handle(ContentGrabbedEvent message)
        {
            var grabMessage = new GrabMessage
            {
                Message = GetMessage(message.RemoteContent.Game, message.RemoteContent.Contents, message.RemoteContent.ParsedContentInfo.Criteria),
                Game = message.RemoteContent.Game,
                RemoteContent = message.RemoteContent,
                DownloadClientType = message.DownloadClient,
                DownloadClientName = message.DownloadClientName,
                DownloadId = message.DownloadId
            };

            foreach (var notification in _notificationFactory.OnGrabEnabled())
            {
                try
                {
                    if (!ShouldHandleGame(notification.Definition, message.RemoteContent.Game))
                    {
                        continue;
                    }

                    notification.OnGrab(grabMessage);
                    _notificationStatusService.RecordSuccess(notification.Definition.Id);
                }
                catch (Exception ex)
                {
                    _notificationStatusService.RecordFailure(notification.Definition.Id);
                    _logger.Error(ex, "Unable to send OnGrab notification to {0}", notification.Definition.Name);
                }
            }
        }

        public void Handle(ContentImportedEvent message)
        {
            if (!message.NewDownload)
            {
                return;
            }

            var downloadMessage = new DownloadMessage
            {
                Message = GetMessage(message.ContentInfo.Game, message.ContentInfo.Contents, message.ContentInfo.Criteria),
                Game = message.ContentInfo.Game,
                ContentInfo = message.ContentInfo,
                ContentFile = message.ImportedContent,
                OldFiles = message.OldFiles,
                SourcePath = message.ContentInfo.Path,
                DownloadClientInfo = message.DownloadClientInfo,
                DownloadId = message.DownloadId,
                Release = message.ContentInfo.Release
            };

            foreach (var notification in _notificationFactory.OnDownloadEnabled())
            {
                try
                {
                    if (ShouldHandleGame(notification.Definition, message.ContentInfo.Game))
                    {
                        if (downloadMessage.OldFiles.Empty() || ((NotificationDefinition)notification.Definition).OnUpgrade)
                        {
                            notification.OnDownload(downloadMessage);
                            _notificationStatusService.RecordSuccess(notification.Definition.Id);
                        }
                    }
                }
                catch (Exception ex)
                {
                    _notificationStatusService.RecordFailure(notification.Definition.Id);
                    _logger.Warn(ex, "Unable to send OnDownload notification to: " + notification.Definition.Name);
                }
            }
        }

        public void Handle(DownloadCompletedEvent message)
        {
            var game = message.Game;
            var contents = message.Contents;
            var parsedContentInfo = message.TrackedDownload.RemoteContent.ParsedContentInfo;

            var downloadMessage = new ImportCompleteMessage
            {
                Message = GetMessage(game, contents, parsedContentInfo.Criteria),
                Game = game,
                Contents = contents,
                ContentFiles = message.ContentFiles,
                DownloadClientInfo = message.TrackedDownload.DownloadItem.DownloadClientInfo,
                DownloadId = message.TrackedDownload.DownloadItem.DownloadId,
                Release = message.Release,
                SourcePath = message.TrackedDownload.DownloadItem.OutputPath.FullPath,
                DestinationPath = GetDestinationPath(message.ContentFiles),
                ReleaseGroup = parsedContentInfo.ReleaseGroup,
                Criteria = parsedContentInfo.Criteria
            };

            foreach (var notification in _notificationFactory.OnImportCompleteEnabled())
            {
                try
                {
                    if (ShouldHandleGame(notification.Definition, game))
                    {
                        if (((NotificationDefinition)notification.Definition).OnImportComplete)
                        {
                            notification.OnImportComplete(downloadMessage);
                            _notificationStatusService.RecordSuccess(notification.Definition.Id);
                        }
                    }
                }
                catch (Exception ex)
                {
                    _notificationStatusService.RecordFailure(notification.Definition.Id);
                    _logger.Warn(ex, "Unable to send OnImportComplete notification to: " + notification.Definition.Name);
                }
            }
        }

        public void Handle(UntrackedDownloadCompletedEvent message)
        {
            var game = message.Game;
            var contents = message.Contents;
            var parsedContentInfo = message.ParsedContentInfo;

            var downloadMessage = new ImportCompleteMessage
            {
                Message = GetMessage(game, contents, parsedContentInfo.Criteria),
                Game = game,
                Contents = contents,
                ContentFiles = message.ContentFiles,
                SourcePath = message.SourcePath,
                SourceTitle = parsedContentInfo.ReleaseTitle,
                DestinationPath = GetDestinationPath(message.ContentFiles),
                ReleaseGroup = parsedContentInfo.ReleaseGroup,
                Criteria = parsedContentInfo.Criteria
            };

            foreach (var notification in _notificationFactory.OnImportCompleteEnabled())
            {
                try
                {
                    if (ShouldHandleGame(notification.Definition, game))
                    {
                        if (((NotificationDefinition)notification.Definition).OnImportComplete)
                        {
                            notification.OnImportComplete(downloadMessage);
                            _notificationStatusService.RecordSuccess(notification.Definition.Id);
                        }
                    }
                }
                catch (Exception ex)
                {
                    _notificationStatusService.RecordFailure(notification.Definition.Id);
                    _logger.Warn(ex, "Unable to send OnImportComplete notification to: " + notification.Definition.Name);
                }
            }
        }

        public void Handle(GameRenamedEvent message)
        {
            foreach (var notification in _notificationFactory.OnRenameEnabled())
            {
                try
                {
                    if (ShouldHandleGame(notification.Definition, message.Game))
                    {
                        notification.OnRename(message.Game, message.RenamedFiles);
                        _notificationStatusService.RecordSuccess(notification.Definition.Id);
                    }
                }
                catch (Exception ex)
                {
                    _notificationStatusService.RecordFailure(notification.Definition.Id);
                    _logger.Warn(ex, "Unable to send OnRename notification to: " + notification.Definition.Name);
                }
            }
        }

        public void Handle(ManualInteractionRequiredEvent message)
        {
            var game = message.RemoteContent?.Game;
            var mess = "";

            if (game != null)
            {
                mess = GetMessage(game, message.RemoteContent.Contents, message.RemoteContent.ParsedContentInfo.Criteria);
            }

            if (mess.IsNullOrWhiteSpace() && message.TrackedDownload.DownloadItem != null)
            {
                mess = message.TrackedDownload.DownloadItem.Title;
            }

            if (mess.IsNullOrWhiteSpace())
            {
                return;
            }

            var manualInteractionMessage = new ManualInteractionRequiredMessage
            {
                Message = mess,
                Game = game,
                RemoteContent = message.RemoteContent,
                TrackedDownload = message.TrackedDownload,
                DownloadClientInfo = message.TrackedDownload.DownloadItem?.DownloadClientInfo,
                DownloadId = message.TrackedDownload.DownloadItem?.DownloadId,
                Release = message.Release
            };

            foreach (var notification in _notificationFactory.OnManualInteractionEnabled())
            {
                try
                {
                    if (!ShouldHandleGame(notification.Definition, message.RemoteContent?.Game))
                    {
                        continue;
                    }

                    notification.OnManualInteractionRequired(manualInteractionMessage);
                    _notificationStatusService.RecordSuccess(notification.Definition.Id);
                }
                catch (Exception ex)
                {
                    _notificationStatusService.RecordFailure(notification.Definition.Id);
                    _logger.Error(ex, "Unable to send OnManualInteractionRequired notification to {0}", notification.Definition.Name);
                }
            }
        }

        public void Handle(ContentFileDeletedEvent message)
        {
            // Nothing was deleted: a script or a media server would take the element for lost
            if (message.Reason == MediaFiles.DeleteMediaFileReason.Unlinked)
            {
                _logger.Trace("Skipping notification for a file that was only unlinked");

                return;
            }

            if (message.ContentFile.Contents.Value.Empty())
            {
                _logger.Trace("Skipping notification for deleted file without a content (content metadata was removed)");

                return;
            }

            var deleteMessage = new ContentFileDeleteMessage();
            deleteMessage.Message = GetMessage(message.ContentFile.Game, message.ContentFile.Contents, message.ContentFile.Criteria);
            deleteMessage.Game = message.ContentFile.Game;
            deleteMessage.ContentFile = message.ContentFile;
            deleteMessage.Reason = message.Reason;

            foreach (var notification in _notificationFactory.OnContentFileDeleteEnabled())
            {
                try
                {
                    if (message.Reason != MediaFiles.DeleteMediaFileReason.Upgrade || ((NotificationDefinition)notification.Definition).OnContentFileDeleteForUpgrade)
                    {
                        if (ShouldHandleGame(notification.Definition, deleteMessage.ContentFile.Game))
                        {
                            notification.OnContentFileDelete(deleteMessage);
                            _notificationStatusService.RecordSuccess(notification.Definition.Id);
                        }
                    }
                }
                catch (Exception ex)
                {
                    _notificationStatusService.RecordFailure(notification.Definition.Id);
                    _logger.Warn(ex, "Unable to send OnContentFileDelete notification to: " + notification.Definition.Name);
                }
            }
        }

        public void Handle(GameAddCompletedEvent message)
        {
            var game = message.Game;
            var addMessage = new GameAddMessage
            {
                Game = game,
                Message = game.Title
            };

            foreach (var notification in _notificationFactory.OnGameAddEnabled())
            {
                try
                {
                    if (ShouldHandleGame(notification.Definition, game))
                    {
                        notification.OnGameAdd(addMessage);
                        _notificationStatusService.RecordSuccess(notification.Definition.Id);
                    }
                }
                catch (Exception ex)
                {
                    _notificationStatusService.RecordFailure(notification.Definition.Id);
                    _logger.Warn(ex, "Unable to send OnGameAdd notification to: " + notification.Definition.Name);
                }
            }
        }

        public void Handle(GameDeletedEvent message)
        {
            foreach (var game in message.Games)
            {
                var deletedFiles = message.DeleteFiles
                    ? message.ContentFiles.Where(f => f.GameId == game.Id && _diskElementService.CanRemove(f, out _, message)).ToList()
                    : [];
                var deleteMessage = new GameDeleteMessage(game, deletedFiles, message.DeleteFiles);

                foreach (var notification in _notificationFactory.OnGameDeleteEnabled())
                {
                    try
                    {
                        if (ShouldHandleGame(notification.Definition, deleteMessage.Game))
                        {
                            notification.OnGameDelete(deleteMessage);
                            _notificationStatusService.RecordSuccess(notification.Definition.Id);
                        }
                    }
                    catch (Exception ex)
                    {
                        _notificationStatusService.RecordFailure(notification.Definition.Id);
                        _logger.Warn(ex, "Unable to send OnGameDelete notification to: " + notification.Definition.Name);
                    }
                }
            }
        }

        public void Handle(HealthCheckFailedEvent message)
        {
            // Don't send health check notifications during the start up grace period,
            // once that duration expires they they'll be retested and fired off if necessary.

            if (message.IsInStartupGracePeriod)
            {
                return;
            }

            foreach (var notification in _notificationFactory.OnHealthIssueEnabled())
            {
                try
                {
                    if (ShouldHandleHealthFailure(message.HealthCheck, ((NotificationDefinition)notification.Definition).IncludeHealthWarnings))
                    {
                        notification.OnHealthIssue(message.HealthCheck);
                        _notificationStatusService.RecordSuccess(notification.Definition.Id);
                    }
                }
                catch (Exception ex)
                {
                    _notificationStatusService.RecordFailure(notification.Definition.Id);
                    _logger.Warn(ex, "Unable to send OnHealthIssue notification to: " + notification.Definition.Name);
                }
            }
        }

        public void Handle(HealthCheckRestoredEvent message)
        {
            if (message.IsInStartupGracePeriod)
            {
                return;
            }

            foreach (var notification in _notificationFactory.OnHealthRestoredEnabled())
            {
                try
                {
                    if (ShouldHandleHealthFailure(message.PreviousCheck, ((NotificationDefinition)notification.Definition).IncludeHealthWarnings))
                    {
                        notification.OnHealthRestored(message.PreviousCheck);
                        _notificationStatusService.RecordSuccess(notification.Definition.Id);
                    }
                }
                catch (Exception ex)
                {
                    _notificationStatusService.RecordFailure(notification.Definition.Id);
                    _logger.Warn(ex, "Unable to send OnHealthRestored notification to: " + notification.Definition.Name);
                }
            }
        }
    }
}
