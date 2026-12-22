namespace Sonarr.Api.V5.Queue
{
    public class QueuePortResource
    {
        public int PlatformId { get; set; }
        public int EpisodeCount { get; set; }
        public int EpisodesWithFilesCount { get; set; }
    }
}
