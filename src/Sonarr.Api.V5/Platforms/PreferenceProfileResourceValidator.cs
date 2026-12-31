using FluentValidation;
using FluentValidation.Validators;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.Profiles.Preferences;

namespace Sonarr.Api.V5.Platforms;

public class PreferenceProfileResourceValidator : AbstractValidator<PreferenceProfileResource>
{
    public PreferenceProfileResourceValidator(IReadOnlyCollection<string> platformFormats, ICustomFormatService customFormatService)
    {
        RuleFor(p => p.Languages).Cascade(CascadeMode.Stop).NotNull().Custom((items, context) =>
        {
            Validate(context, "language", items.ConvertAll(i => (i.Language?.Id, i.Allowed)), PreferenceProfile.KnownLanguages.Select(l => (int?)l.Id).ToList());
        });

        RuleFor(p => p.Regions).Cascade(CascadeMode.Stop).NotNull().Custom((items, context) =>
        {
            Validate(context, "region", items.ConvertAll(i => (i.Region, i.Allowed)), PreferenceProfile.KnownRegions);
        });

        RuleFor(p => p.Formats).Cascade(CascadeMode.Stop).NotNull().Custom((items, context) =>
        {
            Validate(context, "format", items.ConvertAll(i => (i.Format, i.Allowed)), platformFormats);
        });

        RuleFor(p => p.CustomFormatItems).Cascade(CascadeMode.Stop).NotNull().Custom((items, context) =>
        {
            var ids = items.Select(i => i.Format).ToList();

            if (ids.Distinct().Count() != ids.Count || !ids.ToHashSet().SetEquals(customFormatService.All().Select(f => f.Id)))
            {
                context.AddFailure("All Custom Formats and no extra ones need to be present inside your Profile! Try refreshing your browser.");
            }
        });

        RuleFor(p => p.MinCustomFormatScore)
            .Must((profile, minimum) => minimum <= profile.CustomFormatItems.Where(i => i.Score > 0).Sum(i => i.Score))
            .When(p => p.CustomFormatItems != null)
            .WithMessage("Minimum Custom Format Score can never be satisfied");
    }

    private static void Validate<T>(CustomContext context, string name, List<(T Value, bool Allowed)> items, IReadOnlyCollection<T> known)
    {
        var values = items.Select(i => i.Value).ToList();

        if (values.Except(known).Any())
        {
            context.AddFailure($"Contains an unknown {name}");
        }

        if (values.Distinct().Count() != values.Count)
        {
            context.AddFailure($"Contains the same {name} twice");
        }

        // PC has no format, so there is none to allow
        if (known.Any() && items.None(i => i.Allowed))
        {
            context.AddFailure($"At least one {name} must be allowed");
        }
    }
}
