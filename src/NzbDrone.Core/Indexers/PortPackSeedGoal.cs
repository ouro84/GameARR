using NzbDrone.Core.Annotations;

namespace NzbDrone.Core.Indexers;

public enum PortPackSeedGoal
{
    [FieldOption(Label = "IndexerSettingsPortPackSeedGoalUseStandardGoals")]
    UseStandardSeedGoal = 0,
    [FieldOption(Label = "IndexerSettingsPortPackSeedGoalUsePortPackGoals")]
    UsePortPackSeedGoal = 1
}
