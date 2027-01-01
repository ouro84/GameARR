using System.Text.RegularExpressions;

namespace NzbDrone.Core.Parser;

public static class GameTitleYear
{
    private static readonly Regex YearRegex = new(@"^(?<title>.*\S)[\s(\[]+(?<year>(?:19|20)\d{2})[)\]]?$", RegexOptions.Compiled);

    // The title as it is, and no year, when it does not end with one
    public static (string Title, int? Year) Split(string title)
    {
        var match = YearRegex.Match(title);

        return match.Success ? (match.Groups["title"].Value, int.Parse(match.Groups["year"].Value)) : (title, null);
    }
}
