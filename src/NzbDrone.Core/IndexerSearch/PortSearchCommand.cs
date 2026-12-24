using NzbDrone.Core.Messaging.Commands;

namespace NzbDrone.Core.IndexerSearch
{
    public class PortSearchCommand : Command
    {
        public int GameId { get; set; }
        public int PlatformId { get; set; }

        public override bool SendUpdatesToClient => true;
    }
}
