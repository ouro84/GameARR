using System;
using NzbDrone.Core.Download.Clients;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.Indexers
{
    public interface ISeedConfigProvider
    {
        TorrentSeedConfiguration GetSeedConfiguration(RemoteContent release);
        TorrentSeedConfiguration GetSeedConfiguration(int indexerId, bool fullPort);
    }

    public class SeedConfigProvider : ISeedConfigProvider
    {
        private readonly ICachedIndexerSettingsProvider _cachedIndexerSettingsProvider;

        public SeedConfigProvider(ICachedIndexerSettingsProvider cachedIndexerSettingsProvider)
        {
            _cachedIndexerSettingsProvider = cachedIndexerSettingsProvider;
        }

        public TorrentSeedConfiguration GetSeedConfiguration(RemoteContent remoteContent)
        {
            if (remoteContent.Release.DownloadProtocol != DownloadProtocol.Torrent)
            {
                return null;
            }

            if (remoteContent.Release.IndexerId == 0)
            {
                return null;
            }

            return GetSeedConfiguration(remoteContent.Release.IndexerId, remoteContent.ParsedContentInfo.FullPort);
        }

        public TorrentSeedConfiguration GetSeedConfiguration(int indexerId, bool fullPort)
        {
            if (indexerId == 0)
            {
                return null;
            }

            var settings = _cachedIndexerSettingsProvider.GetSettings(indexerId);
            var seedCriteria = settings?.SeedCriteriaSettings;

            if (seedCriteria == null)
            {
                return null;
            }

            var usePortPackSeedGoal = (PortPackSeedGoal)seedCriteria.PortPackSeedGoal == PortPackSeedGoal.UsePortPackSeedGoal;

            var seedConfig = new TorrentSeedConfiguration
            {
                Ratio = (fullPort && usePortPackSeedGoal)
                    ? seedCriteria.PortPackSeedRatio
                    : seedCriteria.SeedRatio
            };

            var seedTime = (fullPort && usePortPackSeedGoal) ? seedCriteria.PortPackSeedTime : seedCriteria.SeedTime;
            if (seedTime.HasValue)
            {
                seedConfig.SeedTime = TimeSpan.FromMinutes(seedTime.Value);
            }

            return seedConfig;
        }
    }
}
