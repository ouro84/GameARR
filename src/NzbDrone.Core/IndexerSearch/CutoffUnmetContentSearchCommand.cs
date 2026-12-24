using System.Collections.Generic;
using NzbDrone.Core.Messaging.Commands;

namespace NzbDrone.Core.IndexerSearch
{
    public class CutoffUnmetContentSearchCommand : Command
    {
        public int? GameId { get; set; }
        public bool Monitored { get; set; }
        public List<int> GameIds { get; set; } = [];
        public List<int> QualityProfileIds { get; set; } = [];
        public HashSet<int> GameTags { get; set; } = [];
        public List<int> Quality { get; set; } = [];

        public override bool SendUpdatesToClient
        {
            get
            {
                return true;
            }
        }

        public CutoffUnmetContentSearchCommand()
        {
            Monitored = true;
        }

        public CutoffUnmetContentSearchCommand(int gameId)
        {
            GameId = gameId;
            Monitored = true;
        }
    }
}
