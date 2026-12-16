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
            if (message.Game.SeriesType != message.OldGame.SeriesType ||
                message.Game.Language != message.OldGame.Language ||
                message.Game.SeasonType != message.OldGame.SeasonType)
            {
                _commandQueueManager.Push(new RefreshSeriesCommand([message.Game.Id], false));
            }
        }
    }
}
