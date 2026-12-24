using System.Collections.Generic;
using NzbDrone.Common.Messaging;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.MediaFiles.Events
{
    public class GameRenamedEvent : IEvent
    {
        public Game Game { get; private set; }
        public List<RenamedContentFile> RenamedFiles { get; private set; }

        public GameRenamedEvent(Game game, List<RenamedContentFile> renamedFiles)
        {
            Game = game;
            RenamedFiles = renamedFiles;
        }
    }
}
