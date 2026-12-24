using Equ;
using FluentValidation;
using NzbDrone.Core.Annotations;
using NzbDrone.Core.Validation;

namespace NzbDrone.Core.Indexers
{
    public class SeedCriteriaSettingsValidator : AbstractValidator<SeedCriteriaSettings>
    {
        public SeedCriteriaSettingsValidator(double seedRatioMinimum = 0.0, int seedTimeMinimum = 0, int portPackSeedTimeMinimum = 0)
        {
            RuleFor(c => c.SeedRatio).GreaterThan(0.0)
                .When(c => c.SeedRatio.HasValue)
                .AsWarning().WithMessage("Should be greater than zero");

            RuleFor(c => c.SeedTime).GreaterThan(0)
                .When(c => c.SeedTime.HasValue)
                .AsWarning().WithMessage("Should be greater than zero");

            RuleFor(c => c.PortPackSeedRatio).GreaterThan(0.0)
                .When(c => c.PortPackSeedRatio.HasValue)
                .AsWarning().WithMessage("Should be greater than zero");

            RuleFor(c => c.PortPackSeedTime).GreaterThan(0)
                .When(c => c.PortPackSeedTime.HasValue)
                .AsWarning().WithMessage("Should be greater than zero");

            if (seedRatioMinimum != 0.0)
            {
                RuleFor(c => c.SeedRatio).GreaterThanOrEqualTo(seedRatioMinimum)
                    .When(c => c.SeedRatio > 0.0)
                    .AsWarning()
                    .WithMessage($"Under {seedRatioMinimum} leads to H&R");

                RuleFor(c => c.PortPackSeedRatio).GreaterThanOrEqualTo(seedRatioMinimum)
                    .When(c => c.PortPackSeedRatio > 0.0)
                    .AsWarning()
                    .WithMessage($"Under {seedRatioMinimum} leads to H&R");
            }

            if (seedTimeMinimum != 0)
            {
                RuleFor(c => c.SeedTime).GreaterThanOrEqualTo(seedTimeMinimum)
                    .When(c => c.SeedTime > 0)
                    .AsWarning()
                    .WithMessage($"Under {seedTimeMinimum} leads to H&R");
            }

            if (portPackSeedTimeMinimum != 0)
            {
                RuleFor(c => c.PortPackSeedTime).GreaterThanOrEqualTo(portPackSeedTimeMinimum)
                    .When(c => c.PortPackSeedTime > 0)
                    .AsWarning()
                    .WithMessage($"Under {portPackSeedTimeMinimum} leads to H&R");
            }
        }
    }

    public class SeedCriteriaSettings : PropertywiseEquatable<SeedCriteriaSettings>
    {
        [FieldDefinition(0, Type = FieldType.Number, Label = "IndexerSettingsSeedRatio", HelpText = "IndexerSettingsSeedRatioHelpText")]
        public double? SeedRatio { get; set; }

        [FieldDefinition(1, Type = FieldType.Number, Label = "IndexerSettingsSeedTime", Unit = "minutes", HelpText = "IndexerSettingsSeedTimeHelpText")]
        public int? SeedTime { get; set; }

        [FieldDefinition(2, Type = FieldType.Select, Label = "IndexerSettingsPortPackSeedGoal", SelectOptions = typeof(PortPackSeedGoal), HelpText = "IndexerSettingsPortPackSeedGoalHelpText")]
        public int PortPackSeedGoal { get; set; }

        [FieldDefinition(3, Type = FieldType.Number, Label = "IndexerSettingsPortPackSeedRatio", HelpText = "IndexerSettingsPortPackSeedRatioHelpText")]
        public double? PortPackSeedRatio { get; set; }

        [FieldDefinition(4, Type = FieldType.Number, Label = "IndexerSettingsPortPackSeedTime", Unit = "minutes", HelpText = "IndexerSettingsPortPackSeedTimeHelpText")]
        public int? PortPackSeedTime { get; set; }
    }
}
