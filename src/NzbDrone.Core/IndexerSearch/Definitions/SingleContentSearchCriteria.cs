namespace NzbDrone.Core.IndexerSearch.Definitions
{
    public class SingleContentSearchCriteria : SearchCriteriaBase
    {
        public int ContentNumber { get; set; }
        public int PlatformId { get; set; }

        public override string ToString()
        {
            return string.Format("[{0} : S{1:00}E{2:00}]", Game.Title, PlatformId, ContentNumber);
        }
    }
}
