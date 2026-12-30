using System.Text.RegularExpressions;
using NzbDrone.Common.Extensions;

namespace NzbDrone.Core.Parser;

// A Variante sells the same Port under another name: Deluxe Edition, GOTY, Soundtrack Bundle.
// "Definitive", "Enhanced", "Anniversary", "Remastered", "Final Cut" and "Pocket Edition" are
// left out on purpose: they name a remaster, a distinct Game with its own IGDB entry.
public static class GameVariant
{
    private static readonly Regex VariantRegex = new(@"(?<=\S)[\s:,.&+(\[-]+(?:and\s+)?(?:
            (?:(?:digital|deluxe|special|ultimate|complete|premium|gold|platinum|legendary|limited|standard|extended|collector'?s?|goty|game\s+of\s+the\s+year|day\s+one|year\s+one|soundtrack|supporter|vip|launch|windows|nintendo\s+switch(?:\s+2)?|switch\s+2)\s+)+(?:edition|bundle)(?:\s+edition)?
            |complete
            |goty
            |game\s+of\s+the\s+year
            |platinum
            |ec
            |edition\s+collector
            |director'?s\s+cut
        )[\s)\]]*$",
        RegexOptions.IgnoreCase | RegexOptions.IgnorePatternWhitespace | RegexOptions.Compiled);

    public static string Remove(string title)
    {
        if (title.IsNullOrWhiteSpace())
        {
            return title;
        }

        // "Deluxe Edition & Soundtrack Bundle" holds two of them
        string previous;

        do
        {
            previous = title;
            title = VariantRegex.Replace(title, string.Empty);
        }
        while (title != previous);

        return title;
    }
}
