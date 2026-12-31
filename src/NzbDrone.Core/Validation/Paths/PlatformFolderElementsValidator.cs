using System.Linq;
using FluentValidation.Validators;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Platforms;

namespace NzbDrone.Core.Validation.Paths
{
    // For the folder of a Platform: nothing is moved, so the games of the Platform must already be in the new folder.
    // The next scan would remove from the library those that are not.
    public class PlatformFolderElementsValidator : PropertyValidator
    {
        private const int MaxListed = 20;

        private readonly IPlatformFolderService _platformFolderService;

        public PlatformFolderElementsValidator(IPlatformFolderService platformFolderService)
        {
            _platformFolderService = platformFolderService;
        }

        protected override string GetDefaultMessageTemplate() => "{problem}. GameARR does not move them: {missing}";

        protected override bool IsValid(PropertyValidatorContext context)
        {
            if (context.PropertyValue == null)
            {
                return true;
            }

            dynamic instance = context.ParentContext.InstanceToValidate;
            var path = context.PropertyValue.ToString();
            var missing = _platformFolderService.FindMissingElements((int)instance.Id, path);

            if (missing.Empty())
            {
                return true;
            }

            var listed = string.Join(", ", missing.Take(MaxListed).Select(name => $"'{name}'"));
            var others = missing.Count - MaxListed;

            context.MessageFormatter.AppendArgument("problem", path.IsNullOrWhiteSpace()
                ? "The folder cannot be removed, it holds games of this platform"
                : $"Games of this platform are not in '{path}'");
            context.MessageFormatter.AppendArgument("missing", others > 0 ? $"{listed} and {others} more" : listed);

            return false;
        }
    }
}
