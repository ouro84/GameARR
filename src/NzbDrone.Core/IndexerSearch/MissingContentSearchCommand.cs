using System.Collections.Generic;
using NzbDrone.Core.Messaging.Commands;

namespace NzbDrone.Core.IndexerSearch
{
    public class MissingContentSearchCommand : Command
    {
        public int? GameId { get; set; }
        public bool Monitored { get; set; }
        public List<int> GameIds { get; set; } = [];
        public List<int> QualityProfileIds { get; set; } = [];
        public HashSet<int> GameTags { get; set; } = [];

        public override bool SendUpdatesToClient => true;

        public MissingContentSearchCommand()
        {
            Monitored = true;
        }

        public MissingContentSearchCommand(int gameId)
        {
            GameId = gameId;
            Monitored = true;
        }
    }
}
