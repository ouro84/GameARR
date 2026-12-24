using System.Collections.Generic;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.IndexerSearch
{
    public class ContentSearchGroup
    {
        public int GameId { get; set; }
        public int PlatformId { get; set; }
        public List<Content> Contents { get; set; }
    }
}
