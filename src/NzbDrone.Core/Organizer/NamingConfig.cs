using NzbDrone.Core.Datastore;

namespace NzbDrone.Core.Organizer
{
    public class NamingConfig : ModelBase
    {
        public static NamingConfig Default => new NamingConfig
        {
            RenameContents = true,
            ReplaceIllegalCharacters = true,
            ColonReplacementFormat = ColonReplacementFormat.Smart,
            CustomColonReplacementFormat = string.Empty,
            StandardContentFormat = "{Game Title} ({Game Year})",
            GameFolderFormat = "{Game Title} ({Game Year})",
            PortFolderFormat = "{Platform}"
        };

        public bool RenameContents { get; set; }
        public bool ReplaceIllegalCharacters { get; set; }
        public ColonReplacementFormat ColonReplacementFormat { get; set; }
        public string CustomColonReplacementFormat { get; set; }
        public string StandardContentFormat { get; set; }
        public string GameFolderFormat { get; set; }
        public string PortFolderFormat { get; set; }
    }
}
