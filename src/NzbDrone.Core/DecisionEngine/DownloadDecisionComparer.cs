using System;
using System.Collections.Generic;
using System.Linq;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Profiles.Delay;
using NzbDrone.Core.Qualities;

namespace NzbDrone.Core.DecisionEngine
{
    public class DownloadDecisionComparer : IComparer<DownloadDecision>
    {
        private readonly IConfigService _configService;
        private readonly IDelayProfileService _delayProfileService;

        public delegate int CompareDelegate(DownloadDecision x, DownloadDecision y);
        public delegate int CompareDelegate<TSubject, TValue>(DownloadDecision x, DownloadDecision y);

        public DownloadDecisionComparer(IConfigService configService, IDelayProfileService delayProfileService)
        {
            _configService = configService;
            _delayProfileService = delayProfileService;
        }

        public int Compare(DownloadDecision x, DownloadDecision y)
        {
            var comparers = new List<CompareDelegate>
            {
                CompareQuality,
                CompareCustomFormatScore,
                CompareProtocol,
                CompareEpisodeCount,
                CompareEpisodeNumber,
                CompareIndexerPriority,
                ComparePeersIfTorrent,
                CompareAgeIfUsenet,
                CompareSize
            };

            return comparers.Select(comparer => comparer(x, y)).FirstOrDefault(result => result != 0);
        }

        private int CompareBy<TSubject, TValue>(TSubject left, TSubject right, Func<TSubject, TValue> funcValue)
            where TValue : IComparable<TValue>
        {
            var leftValue = funcValue(left);
            var rightValue = funcValue(right);

            return leftValue.CompareTo(rightValue);
        }

        private int CompareByReverse<TSubject, TValue>(TSubject left, TSubject right, Func<TSubject, TValue> funcValue)
            where TValue : IComparable<TValue>
        {
            return CompareBy(left, right, funcValue) * -1;
        }

        private int CompareAll(params int[] comparers)
        {
            return comparers.Select(comparer => comparer).FirstOrDefault(result => result != 0);
        }

        private int CompareIndexerPriority(DownloadDecision x, DownloadDecision y)
        {
            return CompareByReverse(x.RemoteContent.Release, y.RemoteContent.Release, release => release.IndexerPriority);
        }

        private int CompareQuality(DownloadDecision x, DownloadDecision y)
        {
            if (_configService.DownloadPropersAndRepacks == ProperDownloadTypes.DoNotPrefer)
            {
                return CompareBy(x.RemoteContent, y.RemoteContent, remoteContent => remoteContent.Game.QualityProfile.Value.GetIndex(remoteContent.ParsedContentInfo.Quality.Quality));
            }

            return CompareAll(
                CompareBy(x.RemoteContent, y.RemoteContent, remoteContent => remoteContent.Game.QualityProfile.Value.GetIndex(remoteContent.ParsedContentInfo.Quality.Quality)),
                CompareBy(x.RemoteContent, y.RemoteContent, remoteContent => remoteContent.ParsedContentInfo.Quality.Revision));
        }

        private int CompareCustomFormatScore(DownloadDecision x, DownloadDecision y)
        {
            return CompareBy(x.RemoteContent, y.RemoteContent, remoteMovie => remoteMovie.CustomFormatScore);
        }

        private int CompareProtocol(DownloadDecision x, DownloadDecision y)
        {
            var result = CompareBy(x.RemoteContent, y.RemoteContent, remoteContent =>
            {
                var delayProfile = _delayProfileService.BestForTags(remoteContent.Game.Tags);
                var downloadProtocol = remoteContent.Release.DownloadProtocol;
                return downloadProtocol == delayProfile.PreferredProtocol;
            });

            return result;
        }

        private int CompareEpisodeCount(DownloadDecision x, DownloadDecision y)
        {
            var seasonPackCompare = CompareBy(x.RemoteContent,
                y.RemoteContent,
                remoteContent => remoteContent.ParsedContentInfo.FullPort);

            if (seasonPackCompare != 0)
            {
                return seasonPackCompare;
            }

            return CompareByReverse(x.RemoteContent, y.RemoteContent, remoteContent => remoteContent.Contents.Count);
        }

        private int CompareEpisodeNumber(DownloadDecision x, DownloadDecision y)
        {
            return CompareByReverse(x.RemoteContent, y.RemoteContent, remoteContent => remoteContent.Contents.Select(e => e.ContentNumber).MinOrDefault());
        }

        private int ComparePeersIfTorrent(DownloadDecision x, DownloadDecision y)
        {
            // Different protocols should get caught when checking the preferred protocol,
            // since we're dealing with the same series in our comparisons
            if (x.RemoteContent.Release.DownloadProtocol != DownloadProtocol.Torrent ||
                y.RemoteContent.Release.DownloadProtocol != DownloadProtocol.Torrent)
            {
                return 0;
            }

            return CompareAll(
                CompareBy(x.RemoteContent, y.RemoteContent, remoteContent =>
                {
                    var seeders = TorrentInfo.GetSeeders(remoteContent.Release);

                    return seeders.HasValue && seeders.Value > 0 ? Math.Round(Math.Log10(seeders.Value)) : 0;
                }),
                CompareBy(x.RemoteContent, y.RemoteContent, remoteContent =>
                {
                    var peers = TorrentInfo.GetPeers(remoteContent.Release);

                    return peers.HasValue && peers.Value > 0 ? Math.Round(Math.Log10(peers.Value)) : 0;
                }));
        }

        private int CompareAgeIfUsenet(DownloadDecision x, DownloadDecision y)
        {
            if (x.RemoteContent.Release.DownloadProtocol != DownloadProtocol.Usenet ||
                y.RemoteContent.Release.DownloadProtocol != DownloadProtocol.Usenet)
            {
                return 0;
            }

            return CompareBy(x.RemoteContent, y.RemoteContent, remoteContent =>
            {
                var ageHours = remoteContent.Release.AgeHours;
                var age = remoteContent.Release.Age;

                if (ageHours < 1)
                {
                    return 1000;
                }

                if (ageHours <= 24)
                {
                    return 100;
                }

                if (age <= 7)
                {
                    return 10;
                }

                return Math.Round(Math.Log10(age)) * -1;
            });
        }

        private int CompareSize(DownloadDecision x, DownloadDecision y)
        {
            var sizeCompare =  CompareBy(x.RemoteContent, y.RemoteContent, remoteContent =>
            {
                var qualityProfile = remoteContent.Game.QualityProfile.Value;
                var qualityIndex = qualityProfile.GetIndex(remoteContent.ParsedContentInfo.Quality.Quality, true);
                var qualityOrGroup = qualityProfile.Items[qualityIndex.Index];
                var item = qualityOrGroup.Quality == null ? qualityOrGroup.Items[qualityIndex.GroupIndex] : qualityOrGroup;
                var preferredSize = item.PreferredSize;
                var runtime = GetRuntime(remoteContent);

                // If no value for preferred it means unlimited so fallback to sort largest is best
                if (preferredSize.HasValue && runtime > 0)
                {
                    var preferredReleaseSize = runtime * preferredSize.Value.Megabytes();

                    // Calculate closest to the preferred size
                    return Math.Abs((remoteContent.Release.Size - preferredReleaseSize).Round(200.Megabytes())) * (-1);
                }
                else
                {
                    return remoteContent.Release.Size.Round(200.Megabytes());
                }
            });

            return sizeCompare;
        }

        private static int GetRuntime(RemoteContent remoteContent)
        {
            if (remoteContent.Contents.Count == 0)
            {
                return remoteContent.Game.Runtime;
            }

            return remoteContent.Contents.Sum(episode => episode.Runtime > 0 ? episode.Runtime : remoteContent.Game.Runtime);
        }
    }
}
