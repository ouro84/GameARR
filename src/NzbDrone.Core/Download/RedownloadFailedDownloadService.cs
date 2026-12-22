using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.IndexerSearch;
using NzbDrone.Core.Messaging;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Download
{
    public class RedownloadFailedDownloadService : IHandle<DownloadFailedEvent>
    {
        private readonly IConfigService _configService;
        private readonly IContentService _contentService;
        private readonly IManageCommandQueue _commandQueueManager;
        private readonly Logger _logger;

        public RedownloadFailedDownloadService(IConfigService configService,
                                               IContentService contentService,
                                               IManageCommandQueue commandQueueManager,
                                               Logger logger)
        {
            _configService = configService;
            _contentService = contentService;
            _commandQueueManager = commandQueueManager;
            _logger = logger;
        }

        [EventHandleOrder(EventHandleOrder.Last)]
        public void Handle(DownloadFailedEvent message)
        {
            if (message.SkipRedownload)
            {
                _logger.Debug("Skip redownloading requested by user");
                return;
            }

            if (!_configService.AutoRedownloadFailed)
            {
                _logger.Debug("Auto redownloading failed contents is disabled");
                return;
            }

            if (message.ReleaseSource == ReleaseSourceType.InteractiveSearch && !_configService.AutoRedownloadFailedFromInteractiveSearch)
            {
                _logger.Debug("Auto redownloading failed contents from interactive search is disabled");
                return;
            }

            if (message.ContentIds.Count == 1)
            {
                _logger.Debug("Failed download only contains one content, searching again");

                _commandQueueManager.Push(new EpisodeSearchCommand(message.ContentIds));

                return;
            }

            var remainingContentIds = new List<int>();

            foreach (var port in _contentService.GetContents(message.ContentIds).GroupBy(e => e.PlatformId))
            {
                var contentsInPort = _contentService.GetContentsByPort(message.GameId, port.Key);

                if (port.Count() == contentsInPort.Count)
                {
                    _logger.Debug("Failed download contains entire port {0}, searching again", port.Key);

                    _commandQueueManager.Push(new SeasonSearchCommand
                    {
                        SeriesId = message.GameId,
                        SeasonNumber = port.Key
                    });

                    continue;
                }

                remainingContentIds.AddRange(port.Select(e => e.Id));
            }

            if (remainingContentIds.Any())
            {
                _logger.Debug("Failed download contains multiple contents, probably a double content, searching again");

                _commandQueueManager.Push(new EpisodeSearchCommand(remainingContentIds));
            }
        }
    }
}
