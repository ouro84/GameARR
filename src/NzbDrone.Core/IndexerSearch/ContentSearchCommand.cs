using System.Collections.Generic;
using NzbDrone.Core.Messaging.Commands;

namespace NzbDrone.Core.IndexerSearch
{
    public class ContentSearchCommand : Command
    {
        public List<int> ContentIds { get; set; }

        public override bool SendUpdatesToClient => true;

        public ContentSearchCommand()
        {
        }

        public ContentSearchCommand(List<int> contentIds)
        {
            ContentIds = contentIds;
        }
    }
}
