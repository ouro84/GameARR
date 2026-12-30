using NzbDrone.Core.Annotations;

namespace NzbDrone.Core.Notifications.Telegram
{
    // Maintain the same values as MetadataLinkType

    public enum MetadataLinkPreviewType
    {
        [FieldOption(Label = "None")]
        None = -1,

        [FieldOption(Label = "IMDb")]
        Imdb = 0,

        [FieldOption(Label = "IGDB")]
        Igdb = 1,

        [FieldOption(Label = "TVMaze")]
        Tvmaze = 2
    }
}
