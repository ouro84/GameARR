namespace NzbDrone.Core.DecisionEngine
{
    public enum UpgradeableRejectReason
    {
        None,
        UnknownCriteria,
        CutoffMet,
        HigherPreference,
        UpgradesNotAllowed
    }
}
