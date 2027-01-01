using System.Collections.Generic;
using System.Linq;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Configuration.Events;
using NzbDrone.Core.Localization;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Platforms;
using NzbDrone.Core.Tv;
using NzbDrone.Core.Tv.Events;

namespace NzbDrone.Core.HealthCheck.Checks
{
    [CheckOn(typeof(PreferenceProfilesUpdatedEvent))]
    [CheckOn(typeof(ConfigSavedEvent))]
    [CheckOn(typeof(GameDeletedEvent))]
    [CheckOn(typeof(GameEditedEvent))]
    [CheckOn(typeof(GameBulkEditedEvent))]
    [CheckOn(typeof(GameContentsMonitoredChangedEvent))]
    [CheckOn(typeof(GameRefreshCompleteEvent))]
    [CheckOn(typeof(ContentImportedEvent), CheckOnCondition.FailedOnly)]
    [CheckOn(typeof(ContentImportFailedEvent), CheckOnCondition.SuccessfulOnly)]
    public class PlatformFolderCheck : HealthCheckBase
    {
        private readonly IPlatformService _platformService;
        private readonly IPlatformFolderService _platformFolderService;
        private readonly IPlatformPathService _platformPathService;
        private readonly IContentService _contentService;

        public PlatformFolderCheck(IPlatformService platformService,
                                   IPlatformFolderService platformFolderService,
                                   IPlatformPathService platformPathService,
                                   IContentService contentService,
                                   ILocalizationService localizationService)
            : base(localizationService)
        {
            _platformService = platformService;
            _platformFolderService = platformFolderService;
            _platformPathService = platformPathService;
            _contentService = contentService;
        }

        public override HealthCheck Check()
        {
            var folders = _platformService.GetFolders().ToList();

            // The settings refuse it, but another setting may have changed since
            foreach (var folder in folders)
            {
                var conflict = _platformFolderService.FindConflict(folder.PlatformId, folder.Path);

                if (conflict != null)
                {
                    return new HealthCheck(GetType(),
                        HealthCheckResult.Error,
                        HealthCheckReason.PlatformFolderConflict,
                        _localizationService.GetLocalizedString("PlatformFolderConflictHealthCheckMessage", new Dictionary<string, object>
                        {
                            { "platformName", folder.PlatformName },
                            { "path", folder.Path },
                            { "conflictPath", conflict.Path }
                        }),
                        "#platform-folder-conflict");
                }
            }

            var missingFolders = folders.Where(f => _platformPathService.GetState(f.PlatformId) == PlatformFolderState.Missing).ToList();

            if (missingFolders.Any())
            {
                return GetFoldersCheck(HealthCheckReason.PlatformFolderMissing, "PlatformFolderMissingHealthCheckMessage", missingFolders, "#missing-platform-folder");
            }

            var unpluggedFolders = folders.Where(f => _platformPathService.GetState(f.PlatformId) == PlatformFolderState.Unplugged).ToList();

            if (unpluggedFolders.Any())
            {
                return GetFoldersCheck(HealthCheckReason.PlatformFolderUnplugged, "PlatformFolderUnpluggedHealthCheckMessage", unpluggedFolders, "#unplugged-platform-folder");
            }

            return CheckMonitoredPlatforms();
        }

        // Nothing is imported for these platforms, and only the log of each import would say why
        private HealthCheck CheckMonitoredPlatforms()
        {
            var platformNames = _contentService.GetMonitoredPlatformIds()
                .Where(id => _platformPathService.GetState(id) == PlatformFolderState.NotSet)
                .Select(id => _platformService.GetById(id).Name)
                .Order()
                .ToList();

            if (platformNames.Empty())
            {
                return new HealthCheck(GetType());
            }

            return new HealthCheck(GetType(),
                HealthCheckResult.Warning,
                HealthCheckReason.PlatformFolderNotSet,
                _localizationService.GetLocalizedString("PlatformFolderNotSetHealthCheckMessage", new Dictionary<string, object>
                {
                    { "platforms", string.Join(", ", platformNames) }
                }),
                "#platform-folder-not-set");
        }

        private HealthCheck GetFoldersCheck(HealthCheckReason reason, string message, List<PlatformFolder> folders, string wikiFragment)
        {
            return new HealthCheck(GetType(),
                HealthCheckResult.Error,
                reason,
                _localizationService.GetLocalizedString(message, new Dictionary<string, object>
                {
                    { "platformFolders", string.Join(" | ", folders.Select(f => $"{f.PlatformName}: {f.Path}")) }
                }),
                wikiFragment);
        }
    }
}
