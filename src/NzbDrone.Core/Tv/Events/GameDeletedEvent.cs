using System.Collections.Generic;
using NzbDrone.Common.Messaging;

namespace NzbDrone.Core.Tv.Events
{
    public class GameDeletedEvent : IEvent
    {
        public List<Game> Games { get; private set; }
        public bool DeleteFiles { get; private set; }
        public bool AddImportListExclusion { get; private set; }

        public GameDeletedEvent(List<Game> games, bool deleteFiles, bool addImportListExclusion)
        {
            Games = games;
            DeleteFiles = deleteFiles;
            AddImportListExclusion = addImportListExclusion;
        }
    }
}
