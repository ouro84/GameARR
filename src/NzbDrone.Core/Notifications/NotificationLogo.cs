namespace NzbDrone.Core.Notifications
{
    // The services download the logo themselves, so it needs a public address
    public static class NotificationLogo
    {
        private const string Folder = "https://raw.githubusercontent.com/ouro84/GameARR/main/Logo";

        public const string Small = Folder + "/128.png";
        public const string Large = Folder + "/256.png";

        // 96x96px with outline at 88x88px on a transparent background
        public const string Outline = Folder + "/96-Outline-White.png";
    }
}
