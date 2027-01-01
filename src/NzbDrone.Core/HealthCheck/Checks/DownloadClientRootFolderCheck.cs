using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Datastore.Events;
using NzbDrone.Core.Download;
using NzbDrone.Core.Download.Clients;
using NzbDrone.Core.Localization;
using NzbDrone.Core.Platforms;
using NzbDrone.Core.RemotePathMappings;
using NzbDrone.Core.RootFolders;
using NzbDrone.Core.ThingiProvider.Events;

namespace NzbDrone.Core.HealthCheck.Checks
{
    [CheckOn(typeof(ProviderUpdatedEvent<IDownloadClient>))]
    [CheckOn(typeof(ProviderDeletedEvent<IDownloadClient>))]
    [CheckOn(typeof(ModelEvent<RootFolder>))]
    [CheckOn(typeof(ModelEvent<RemotePathMapping>))]
    [CheckOn(typeof(PreferenceProfilesUpdatedEvent))]

    public class DownloadClientRootFolderCheck : HealthCheckBase, IProvideHealthCheck
    {
        private readonly IProvideDownloadClient _downloadClientProvider;
        private readonly IRootFolderService _rootFolderService;
        private readonly IPlatformService _platformService;
        private readonly IPlatformFolderService _platformFolderService;
        private readonly Logger _logger;

        public DownloadClientRootFolderCheck(IProvideDownloadClient downloadClientProvider,
                                             IRootFolderService rootFolderService,
                                             IPlatformService platformService,
                                             IPlatformFolderService platformFolderService,
                                             Logger logger,
                                             ILocalizationService localizationService)
            : base(localizationService)
        {
            _downloadClientProvider = downloadClientProvider;
            _rootFolderService = rootFolderService;
            _platformService = platformService;
            _platformFolderService = platformFolderService;
            _logger = logger;
        }

        public override HealthCheck Check()
        {
            // Only check clients not in failure status, those get another message
            var clients = _downloadClientProvider.GetDownloadClients(true);

            var rootFolders = _rootFolderService.All();
            var platformFolders = _platformService.GetFolders().ToList();

            foreach (var client in clients)
            {
                try
                {
                    var status = client.GetStatus();
                    var platformFolder = platformFolders.FirstOrDefault(p => status.OutputRootFolders.Any(folder => new OsPath(p.Path).Contains(folder)));

                    // Nothing is imported from there: this one is told first
                    if (platformFolder != null)
                    {
                        return new HealthCheck(GetType(),
                            HealthCheckResult.Warning,
                            HealthCheckReason.DownloadClientPlatformFolder,
                            _localizationService.GetLocalizedString("DownloadClientPlatformFolderHealthCheckMessage", new Dictionary<string, object>
                            {
                                { "downloadClientName", client.Definition.Name },
                                { "platformName", platformFolder.PlatformName },
                                { "platformFolderPath", platformFolder.Path }
                            }),
                            "#downloads-in-root-folder");
                    }

                    foreach (var downloadFolder in status.OutputRootFolders)
                    {
                        var heldFolder = _platformFolderService.FindHeldBy(downloadFolder.FullPath);

                        // A download with the name of the folder of the Platform would be written among its games
                        if (heldFolder != null)
                        {
                            return new HealthCheck(GetType(),
                                HealthCheckResult.Warning,
                                HealthCheckReason.DownloadClientPlatformFolder,
                                _localizationService.GetLocalizedString("DownloadClientHoldsPlatformFolderHealthCheckMessage", new Dictionary<string, object>
                                {
                                    { "downloadClientName", client.Definition.Name },
                                    { "downloadFolderPath", downloadFolder.FullPath },
                                    { "platformName", heldFolder.PlatformName },
                                    { "platformFolderPath", heldFolder.Path }
                                }),
                                "#downloads-in-root-folder");
                        }
                    }

                    var folders = rootFolders.Where(r => status.OutputRootFolders.Any(folder => r.Path.PathEquals(folder.FullPath) || r.Path.IsParentPath(folder.FullPath)));

                    foreach (var folder in folders)
                    {
                        return new HealthCheck(GetType(),
                            HealthCheckResult.Warning,
                            HealthCheckReason.DownloadClientRootFolder,
                            _localizationService.GetLocalizedString("DownloadClientRootFolderHealthCheckMessage", new Dictionary<string, object>
                            {
                                { "downloadClientName", client.Definition.Name },
                                { "rootFolderPath", folder.Path }
                            }),
                            "#downloads-in-root-folder");
                    }
                }
                catch (DownloadClientException ex)
                {
                    _logger.Debug(ex, "Unable to communicate with {0}", client.Definition.Name);
                }
                catch (HttpRequestException ex)
                {
                    _logger.Debug(ex, "Unable to communicate with {0}", client.Definition.Name);
                }
                catch (Exception ex)
                {
                    _logger.Error(ex, "Unknown error occurred in DownloadClientRootFolderCheck HealthCheck");
                }
            }

            return new HealthCheck(GetType());
        }
    }
}
