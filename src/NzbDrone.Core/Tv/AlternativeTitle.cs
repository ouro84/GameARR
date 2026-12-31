using NzbDrone.Core.Datastore;

namespace NzbDrone.Core.Tv;

// Another title of a Game: French, regional or spelled another way ("Hades 2" for "Hades II")
public class AlternativeTitle : IEmbeddedDocument
{
    public string Title { get; set; }
    public string CleanTitle { get; set; }
}
