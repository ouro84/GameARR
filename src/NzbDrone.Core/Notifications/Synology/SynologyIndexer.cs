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
                    Delete(oldFile.ContentFile);
                }

                Add(message.ContentFile);
            }
        }

        public override void OnImportComplete(ImportCompleteMessage message)
        {
            if (Settings.UpdateLibrary)
            {
                message.ContentFiles.ForEach(Add);
            }
        }

        public override void OnRename(Game game, List<RenamedContentFile> renamedFiles)
        {
            if (Settings.UpdateLibrary)
            {
                foreach (var renamedFile in renamedFiles)
                {
                    Delete(renamedFile.PreviousPath, renamedFile.ContentFile.IsFolder);
                    Add(renamedFile.ContentFile);
                }
            }
        }

        public override void OnContentFileDelete(ContentFileDeleteMessage deleteMessage)
        {
            if (Settings.UpdateLibrary)
            {
                Delete(deleteMessage.ContentFile);
            }
        }

        public override void OnGameDelete(GameDeleteMessage deleteMessage)
        {
            if (Settings.UpdateLibrary)
            {
                foreach (var contentFile in deleteMessage.ContentFiles)
                {
                    Delete(contentFile);
                }
            }
        }

        // Only the element: the folder of the Platform holds other games
        private void Add(ContentFile contentFile)
        {
            var fullPath = _platformPathService.GetPath(contentFile);

            if (contentFile.IsFolder)
            {
                _indexerProxy.AddFolder(fullPath);
            }
            else
            {
                _indexerProxy.AddFile(fullPath);
            }
        }

        private void Delete(ContentFile contentFile)
        {
            Delete(_platformPathService.GetPath(contentFile), contentFile.IsFolder);
        }

        private void Delete(string fullPath, bool isFolder)
        {
            if (isFolder)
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
