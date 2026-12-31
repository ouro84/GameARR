using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Core.Download;
using NzbDrone.Core.MediaFiles.ContentImport.Aggregation.Aggregators;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles.ContentImport.Aggregation
{
    public interface IAggregationService
    {
        LocalContent Augment(LocalContent localContent, DownloadClientItem downloadClientItem);
    }

    public class AggregationService : IAggregationService
    {
        private readonly IEnumerable<IAggregateLocalContent> _augmenters;
        private readonly IDiskProvider _diskProvider;
        private readonly Logger _logger;

        public AggregationService(IEnumerable<IAggregateLocalContent> augmenters,
                                 IDiskProvider diskProvider,
                                 Logger logger)
        {
            _augmenters = augmenters.OrderBy(a => a.Order).ToList();
            _diskProvider = diskProvider;
            _logger = logger;
        }

        public LocalContent Augment(LocalContent localContent, DownloadClientItem downloadClientItem)
        {
            if (localContent.DownloadClientContentInfo == null &&
                localContent.FolderContentInfo == null &&
                localContent.FileContentInfo == null)
            {
                throw new AugmentingFailedException("Unable to parse content info from path: {0}", localContent.Path);
            }

            localContent.Size = _diskProvider.GetElementSize(localContent.Path);
            localContent.SceneName = localContent.SceneSource ? SceneNameCalculator.GetSceneName(localContent) : null;

            foreach (var augmenter in _augmenters)
            {
                try
                {
                    augmenter.Aggregate(localContent, downloadClientItem);
                }
                catch (Exception ex)
                {
                    var message = $"Unable to augment information for file: '{localContent.Path}'. Game: {localContent.Game} Error: {ex.Message}";

                    _logger.Warn(ex, message);
                }
            }

            return localContent;
        }
    }
}
