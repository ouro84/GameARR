using System.Collections.Generic;
using System.Linq;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Parser.Model
{
    public static class AmbiguousGamesExtensions
    {
        public static bool IsAmbiguous(this List<Game> games)
        {
            return games is { Count: > 1 };
        }

        public static string ToAmbiguousGamesMessage(this List<Game> games)
        {
            return $"Matches multiple games: {string.Join(", ", games.Select(g => g.Title))}";
        }
    }
}
