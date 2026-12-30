using System.Collections.Generic;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.MetadataSource;

public interface ISearchForNewGame
{
    List<Game> SearchForNewGame(string title);
}
