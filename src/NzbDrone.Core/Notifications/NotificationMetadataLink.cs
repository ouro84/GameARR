namespace NzbDrone.Core.Notifications
{
    public class NotificationMetadataLink
    {
        public string Label { get; set; }
        public string Link { get; set; }

        public NotificationMetadataLink(string label, string link)
        {
            Label = label;
            Link = link;
        }
    }
}
