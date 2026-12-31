namespace NzbDrone.Core.Notifications.Discord
{
    public enum DiscordGrabFieldType
    {
        Overview,
        Rating,
        Genres,
        Criteria,
        Group,
        Size,
        Links,
        Release,
        Poster,
        Fanart,
        Indexer,
        CustomFormats,
        CustomFormatScore
    }

    public enum DiscordImportFieldType
    {
        Overview,
        Rating,
        Genres,
        Criteria,
        Group,
        Size,
        Languages,
        Links,
        Release,
        Poster,
        Fanart,
        CustomFormats,
        CustomFormatScore
    }

    public enum DiscordManualInteractionFieldType
    {
        Overview,
        Rating,
        Genres,
        Criteria,
        Group,
        Size,
        Links,
        DownloadTitle,
        Poster,
        Fanart
    }
}
