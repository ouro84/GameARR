using System;
using System.Collections.Generic;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.MetadataSource;

public interface IProvideGameInfo
{
    Tuple<Game, List<Content>> GetGameInfo(int igdbId);
}
