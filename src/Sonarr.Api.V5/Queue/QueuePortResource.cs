namespace Sonarr.Api.V5.Queue
{
    public class QueuePortResource
    {
        public int PlatformId { get; set; }
        public int ContentCount { get; set; }
        public int ContentsWithFilesCount { get; set; }
    }
}
