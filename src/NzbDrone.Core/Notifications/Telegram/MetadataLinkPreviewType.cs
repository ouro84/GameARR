using NzbDrone.Core.Annotations;

namespace NzbDrone.Core.Notifications.Telegram
{
    public enum MetadataLinkPreviewType
    {
        [FieldOption(Label = "None")]
        None = -1,

        [FieldOption(Label = "IGDB")]
        Igdb = 1
    }
}
