using System.Collections.Generic;
using NzbDrone.Common.Messaging;
using NzbDrone.Core.MediaFiles;

namespace NzbDrone.Core.Tv.Events
{
    public class GameDeletedEvent : IEvent
    {
        public List<Game> Games { get; private set; }

        // Read before the games left the database, where a subscriber deletes these rows at any time
        public List<ContentFile> ContentFiles { get; private set; }
        public bool DeleteFiles { get; private set; }
        public bool AddImportListExclusion { get; private set; }

        public GameDeletedEvent(List<Game> games, List<ContentFile> contentFiles, bool deleteFiles, bool addImportListExclusion)
        {
            Games = games;
            ContentFiles = contentFiles;
            DeleteFiles = deleteFiles;
            AddImportListExclusion = addImportListExclusion;
        }
    }
}
