using System;
using System.Linq;
using NzbDrone.Common.Disk;
using NzbDrone.Core.Localization;
using NzbDrone.Core.Platforms;

namespace NzbDrone.Core.HealthCheck.Checks
{
    public class MountCheck : HealthCheckBase
    {
        private readonly IDiskProvider _diskProvider;
        private readonly IPlatformService _platformService;

        public MountCheck(IDiskProvider diskProvider, IPlatformService platformService, ILocalizationService localizationService)
            : base(localizationService)
        {
            _diskProvider = diskProvider;
            _platformService = platformService;
        }

        public override HealthCheck Check()
        {
            // Not best for optimization but due to possible symlinks and junctions, we get mounts based on platform folder so internals can handle mount resolution.
            var mounts = _platformService.GetFolders()
                .Select(p => new Tuple<IMount, string>(_diskProvider.GetMount(p.Path), p.Path))
                .Where(m => m.Item1 is { MountOptions.IsReadOnly: true })
                .DistinctBy(m => m.Item1.RootDirectory)
                .ToList();

            if (mounts.Any())
            {
                return new HealthCheck(GetType(),
                    HealthCheckResult.Error,
                    HealthCheckReason.MountGame,
                    $"{_localizationService.GetLocalizedString("MountGameHealthCheckMessage")}{string.Join(", ", mounts.Select(m => $"{m.Item1.Name} ({m.Item2})"))}",
                    "#series-mount-ro");
            }

            return new HealthCheck(GetType());
        }
    }
}
