using System.Collections.Generic;
using System.Linq;
using FluentValidation.Results;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.MediaCover;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Notifications.Pushcut
{
    public class Pushcut : NotificationBase<PushcutSettings>
    {
        private readonly IPushcutProxy _proxy;

        public Pushcut(IPushcutProxy proxy)
        {
            _proxy = proxy;
        }

        public override string Name => "Pushcut";

        public override string Link => "https://www.pushcut.io";

        public override ValidationResult Test()
        {
            var failures = new List<ValidationFailure>();

            failures.AddIfNotNull(_proxy.Test(Settings));

            return new ValidationResult(failures);
        }

        public override void OnGrab(GrabMessage grabMessage)
        {
            _proxy.SendNotification(CONTENT_GRABBED_TITLE, grabMessage?.Message, GetPosterUrl(grabMessage.Game), GetLinks(grabMessage.Game), Settings);
        }

        public override void OnDownload(DownloadMessage downloadMessage)
        {
            _proxy.SendNotification(CONTENT_DOWNLOADED_TITLE, downloadMessage.Message, GetPosterUrl(downloadMessage.Game), GetLinks(downloadMessage.Game), Settings);
        }

        public override void OnImportComplete(ImportCompleteMessage message)
        {
            _proxy.SendNotification(IMPORT_COMPLETE_TITLE, message.Message, GetPosterUrl(message.Game), GetLinks(message.Game), Settings);
        }

        public override void OnContentFileDelete(ContentFileDeleteMessage deleteMessage)
        {
            _proxy.SendNotification(CONTENT_DELETED_TITLE, deleteMessage.Message, GetPosterUrl(deleteMessage.Game), GetLinks(deleteMessage.Game), Settings);
        }

        public override void OnGameAdd(GameAddMessage gameAddMessage)
        {
            _proxy.SendNotification(GAME_ADDED_TITLE, $"{gameAddMessage.Game.Title} added to library", GetPosterUrl(gameAddMessage.Game), GetLinks(gameAddMessage.Game), Settings);
        }

        public override void OnGameDelete(GameDeleteMessage deleteMessage)
        {
            _proxy.SendNotification(GAME_DELETED_TITLE, deleteMessage.Message, GetPosterUrl(deleteMessage.Game), GetLinks(deleteMessage.Game), Settings);
        }

        public override void OnHealthIssue(HealthCheck.HealthCheck healthCheck)
        {
            _proxy.SendNotification(HEALTH_ISSUE_TITLE_BRANDED, healthCheck.Message, null, [], Settings);
        }

        public override void OnHealthRestored(HealthCheck.HealthCheck previousCheck)
        {
            _proxy.SendNotification(HEALTH_RESTORED_TITLE_BRANDED, $"The following issue is now resolved: {previousCheck.Message}", null, [], Settings);
        }

        public override void OnApplicationUpdate(ApplicationUpdateMessage updateMessage)
        {
            _proxy.SendNotification(APPLICATION_UPDATE_TITLE_BRANDED, updateMessage.Message, null, [], Settings);
        }

        public override void OnManualInteractionRequired(ManualInteractionRequiredMessage manualInteractionRequiredMessage)
        {
            _proxy.SendNotification(MANUAL_INTERACTION_REQUIRED_TITLE_BRANDED, manualInteractionRequiredMessage.Message, null, [], Settings);
        }

        private string GetPosterUrl(Game game)
        {
            return game.Images.FirstOrDefault(x => x.CoverType == MediaCoverTypes.Poster)?.RemoteUrl;
        }

        private List<NotificationMetadataLink> GetLinks(Game game)
        {
            return NotificationMetadataLinkGenerator.GenerateLinks(game, Settings.MetadataLinks);
        }
    }
}
