using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Tv.Commands;
using NzbDrone.Core.Tv.Events;

namespace NzbDrone.Core.Tv
{
    public class GameEditedService : IHandle<GameEditedEvent>
    {
        private readonly IManageCommandQueue _commandQueueManager;

        public GameEditedService(IManageCommandQueue commandQueueManager)
        {
            _commandQueueManager = commandQueueManager;
        }

        public void Handle(GameEditedEvent message)
        {
            if (message.Series.SeriesType != message.OldSeries.SeriesType ||
                message.Series.Language != message.OldSeries.Language ||
                message.Series.SeasonType != message.OldSeries.SeasonType)
            {
                _commandQueueManager.Push(new RefreshSeriesCommand([message.Series.Id], false));
            }
        }
    }
}
