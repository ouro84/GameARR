using System.Collections.Generic;
using System.Linq;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Configuration.Events;
using NzbDrone.Core.Localization;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Platforms;
using NzbDrone.Core.Tv;
using NzbDrone.Core.Tv.Events;

namespace NzbDrone.Core.HealthCheck.Checks
{
    [CheckOn(typeof(PreferenceProfilesUpdatedEvent))]
    [CheckOn(typeof(ConfigSavedEvent))]
    [CheckOn(typeof(GameDeletedEvent))]
    [CheckOn(typeof(GameMovedEvent))]
    [CheckOn(typeof(ContentImportedEvent), CheckOnCondition.FailedOnly)]
    [CheckOn(typeof(ContentImportFailedEvent), CheckOnCondition.SuccessfulOnly)]
    public class PlatformFolderCheck : HealthCheckBase
    {
        private readonly IPlatformService _platformService;
        private readonly IPlatformFolderService _platformFolderService;
        private readonly IGameService _gameService;
        private readonly IMediaFileService _mediaFileService;
        private readonly IDiskProvider _diskProvider;

        public PlatformFolderCheck(IPlatformService platformService,
                                   IPlatformFolderService platformFolderService,
                                   IGameService gameService,
                                   IMediaFileService mediaFileService,
                                   IDiskProvider diskProvider,
                                   ILocalizationService localizationService)
            : base(localizationService)
        {
            _platformService = platformService;
            _platformFolderService = platformFolderService;
            _gameService = gameService;
            _mediaFileService = mediaFileService;
            _diskProvider = diskProvider;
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

            var missingFolders = folders.Where(f => !f.Path.IsPathValid(PathValidationType.CurrentOs) || !_diskProvider.FolderExists(f.Path)).ToList();

            if (missingFolders.Any())
            {
                return GetFoldersCheck(HealthCheckReason.PlatformFolderMissing, "PlatformFolderMissingHealthCheckMessage", missingFolders, "#missing-platform-folder");
            }

            var unpluggedFolders = folders.Where(IsUnplugged).ToList();

            if (unpluggedFolders.Any())
            {
                return GetFoldersCheck(HealthCheckReason.PlatformFolderUnplugged, "PlatformFolderUnpluggedHealthCheckMessage", unpluggedFolders, "#unplugged-platform-folder");
            }

            return new HealthCheck(GetType());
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

        // The mount point of a disk that is not plugged in is an empty folder
        private bool IsUnplugged(PlatformFolder folder)
        {
            return _diskProvider.FolderEmpty(folder.Path) &&
                   _gameService.GetAllGamePaths()
                       .Where(game => new OsPath(folder.Path).Contains(new OsPath(game.Value)))
                       .Any(game => _mediaFileService.GetFilesByGame(game.Key).Any());
        }
    }
}
