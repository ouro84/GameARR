namespace NzbDrone.Core.Tv
{
    public static class GameTitleNormalizer
    {
        public static string Normalize(string title)
        {
            return Parser.Parser.NormalizeTitle(title).ToLower();
        }
    }
}
