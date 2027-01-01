using System.Collections.Generic;
using System.Linq;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Tv.Commands;
using NzbDrone.Core.Tv.Events;

namespace NzbDrone.Core.Tv
{
    public class GameAddedHandler : IHandle<GameAddedEvent>,
                                      IHandle<GameImportedEvent>
    {
        private readonly IManageCommandQueue _commandQueueManager;

        public GameAddedHandler(IManageCommandQueue commandQueueManager)
        {
            _commandQueueManager = commandQueueManager;
        }

        public void Handle(GameAddedEvent message)
        {
            // Two refreshes at once would create its Contents twice
            if (message.IsRefreshed)
            {
                return;
            }

            _commandQueueManager.Push(new RefreshGameCommand(new List<int> { message.Game.Id }, true));
        }

        public void Handle(GameImportedEvent message)
        {
            _commandQueueManager.PushMany(message.GameIds.Select(s => new RefreshGameCommand(new List<int> { s }, true)).ToList());
        }
    }
}
