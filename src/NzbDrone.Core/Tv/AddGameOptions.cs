namespace NzbDrone.Core.Tv
{
    public class AddGameOptions : MonitoringOptions
    {
        public bool SearchForMissingContents { get; set; }
        public bool SearchForCutoffUnmetContents { get; set; }
    }
}
