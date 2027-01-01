using NzbDrone.Core.Datastore;

namespace NzbDrone.Core.MediaFiles
{
    // A file or a folder that the user took from a Game, still in the folder of its Platform. No scan links it again.
    public class UserUnlinkedElement : ModelBase
    {
        public int PlatformId { get; set; }
        public string Name { get; set; }
    }
}
