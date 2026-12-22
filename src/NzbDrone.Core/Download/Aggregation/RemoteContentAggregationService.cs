using System;
using System.Collections.Generic;
using NLog;
using NzbDrone.Core.Download.Aggregation.Aggregators;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.Download.Aggregation
{
    public interface IRemoteContentAggregationService
    {
        RemoteEpisode Augment(RemoteEpisode remoteContent);
    }

    public class RemoteContentAggregationService : IRemoteContentAggregationService
    {
        private readonly IEnumerable<IAggregateRemoteContent> _augmenters;
        private readonly Logger _logger;

        public RemoteContentAggregationService(IEnumerable<IAggregateRemoteContent> augmenters,
                                  Logger logger)
        {
            _augmenters = augmenters;
            _logger = logger;
        }

        public RemoteEpisode Augment(RemoteEpisode remoteContent)
        {
            if (remoteContent == null)
            {
                return null;
            }

            foreach (var augmenter in _augmenters)
            {
                try
                {
                    augmenter.Aggregate(remoteContent);
                }
                catch (Exception ex)
                {
                    _logger.Warn(ex, ex.Message);
                }
            }

            return remoteContent;
        }
    }
}
