using FluentValidation;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Tv;
using NzbDrone.Core.Validation.Paths;

namespace Sonarr.Api.V5.Games;

public class GameEditorValidator : AbstractValidator<Game>
{
    public GameEditorValidator(RootFolderExistsValidator rootFolderExistsValidator)
    {
        RuleFor(s => s.RootFolderPath).Cascade(CascadeMode.Stop)
            .IsValidPath()
            .SetValidator(rootFolderExistsValidator)
            .When(s => s.RootFolderPath.IsNotNullOrWhiteSpace());
    }
}
