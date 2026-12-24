namespace NzbDrone.Core.IndexerSearch.Definitions
{
    public class PortSearchCriteria : SearchCriteriaBase
    {
        public int PlatformId { get; set; }

        public override string ToString()
        {
            return string.Format("[{0} : S{1:00}]", Game.Title, PlatformId);
        }
    }
}
