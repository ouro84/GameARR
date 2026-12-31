using System.Collections.Generic;
using FluentValidation.Results;
using NzbDrone.Common.EnvironmentInfo;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Localization;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Platforms;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Notifications.Synology
{
    public class SynologyIndexer : NotificationBase<SynologyIndexerSettings>
    {
        private readonly ISynologyIndexerProxy _indexerProxy;
        private readonly ILocalizationService _localizationService;
        private readonly IPlatformPathService _platformPathService;

        public SynologyIndexer(ISynologyIndexerProxy indexerProxy, ILocalizationService localizationService, IPlatformPathService platformPathService)
        {
            _indexerProxy = indexerProxy;
            _localizationService = localizationService;
            _platformPathService = platformPathService;
        }

        public override string Link => "https://www.synology.com";
        public override string Name => "Synology Indexer";

        public override void OnDownload(DownloadMessage message)
        {
            if (Settings.UpdateLibrary)
            {
                foreach (var oldFile in message.OldFiles)
                {
                    Delete(message.Game, oldFile.ContentFile);
                }

                {
                    var fullPath = _platformPathService.GetPath(message.Game, message.ContentFile);

                    _indexerProxy.AddFile(fullPath);
                }
            }
        }

        public override void OnImportComplete(ImportCompleteMessage message)
        {
            if (Settings.UpdateLibrary)
            {
                _indexerProxy.UpdateFolder(message.Game.Path);
            }
        }

        public override void OnRename(Game game, List<RenamedContentFile> renamedFiles)
        {
            if (Settings.UpdateLibrary)
            {
                _indexerProxy.UpdateFolder(game.Path);
            }
        }

        public override void OnContentFileDelete(ContentFileDeleteMessage deleteMessage)
        {
            if (Settings.UpdateLibrary)
            {
                Delete(deleteMessage.Game, deleteMessage.ContentFile);
            }
        }

        public override void OnGameAdd(GameAddMessage message)
        {
            if (Settings.UpdateLibrary)
            {
                _indexerProxy.UpdateFolder(message.Game.Path);
            }
        }

        public override void OnGameDelete(GameDeleteMessage deleteMessage)
        {
            if (Settings.UpdateLibrary)
            {
                foreach (var contentFile in deleteMessage.ContentFiles)
                {
                    Delete(deleteMessage.Game, contentFile);
                }
            }
        }

        private void Delete(Game game, ContentFile contentFile)
        {
            var fullPath = _platformPathService.GetPath(game, contentFile);

            if (contentFile.IsFolder)
            {
                _indexerProxy.DeleteFolder(fullPath);
            }
            else
            {
                _indexerProxy.DeleteFile(fullPath);
            }
        }

        public override ValidationResult Test()
        {
            var failures = new List<ValidationFailure>();

            failures.AddIfNotNull(TestConnection());

            return new ValidationResult(failures);
        }

        protected virtual ValidationFailure TestConnection()
        {
            if (!OsInfo.IsLinux)
            {
                return new ValidationFailure(string.Empty, _localizationService.GetLocalizedString("NotificationsSynologyValidationInvalidOs"));
            }

            if (!_indexerProxy.Test())
            {
                return new ValidationFailure(string.Empty, _localizationService.GetLocalizedString("NotificationsSynologyValidationTestFailed"));
            }

            return null;
        }
    }
}
