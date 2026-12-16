using NLog;
using NzbDrone.Core.IndexerSearch;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Tv.Events;

namespace NzbDrone.Core.Tv
{
    public class GameScannedHandler : IHandle<SeriesScannedEvent>,
                                        IHandle<SeriesScanSkippedEvent>
    {
        private readonly IContentMonitoredService _contentMonitoredService;
        private readonly IGameService _gameService;
        private readonly IManageCommandQueue _commandQueueManager;
        private readonly IContentRefreshedService _contentRefreshedService;
        private readonly IEventAggregator _eventAggregator;

        private readonly Logger _logger;

        public GameScannedHandler(IContentMonitoredService contentMonitoredService,
                                    IGameService gameService,
                                    IManageCommandQueue commandQueueManager,
                                    IContentRefreshedService contentRefreshedService,
                                    IEventAggregator eventAggregator,
                                    Logger logger)
        {
            _contentMonitoredService = contentMonitoredService;
            _gameService = gameService;
            _commandQueueManager = commandQueueManager;
            _contentRefreshedService = contentRefreshedService;
            _eventAggregator = eventAggregator;
            _logger = logger;
        }

        private void HandleScanEvents(Game game)
        {
            var addOptions = game.AddOptions;

            if (addOptions == null)
            {
                _contentRefreshedService.Search(game);
                return;
            }

            _logger.Info("[{0}] was recently added, performing post-add actions", game.Title);
            _contentMonitoredService.SetContentMonitoredStatus(game, addOptions);

            // If both options are enabled search for the whole game, which will only include monitored contents.
            // This way multiple searches for the same port are skipped, though a port that can't be upgraded may be
            // searched, but the logs will be more explicit.

            if (addOptions.SearchForMissingContents && addOptions.SearchForCutoffUnmetContents)
            {
                _commandQueueManager.Push(new SeriesSearchCommand(game.Id));
            }
            else
            {
                if (addOptions.SearchForMissingContents)
                {
                    _commandQueueManager.Push(new MissingEpisodeSearchCommand(game.Id));
                }

                if (addOptions.SearchForCutoffUnmetContents)
                {
                    _commandQueueManager.Push(new CutoffUnmetEpisodeSearchCommand(game.Id));
                }
            }

            game.AddOptions = null;
            _gameService.RemoveAddOptions(game);

            _eventAggregator.PublishEvent(new GameAddCompletedEvent(game));
        }

        public void Handle(SeriesScannedEvent message)
        {
            HandleScanEvents(message.Series);
        }

        public void Handle(SeriesScanSkippedEvent message)
        {
            HandleScanEvents(message.Series);
        }
    }
}
