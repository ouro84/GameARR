using FluentValidation.Validators;
using NzbDrone.Core.Platforms;

namespace NzbDrone.Core.Validation.Paths
{
    // For the folder of a Platform: the id of the validated object is the one of the Platform
    public class PlatformFolderValidator : PropertyValidator
    {
        private readonly IPlatformFolderService _platformFolderService;

        public PlatformFolderValidator(IPlatformFolderService platformFolderService)
        {
            _platformFolderService = platformFolderService;
        }

        protected override string GetDefaultMessageTemplate() => "Path '{path}' is {relationship} {name}: '{conflictPath}'";

        protected override bool IsValid(PropertyValidatorContext context)
        {
            if (context.PropertyValue == null)
            {
                return true;
            }

            dynamic instance = context.ParentContext.InstanceToValidate;
            var path = context.PropertyValue.ToString();
            var conflict = _platformFolderService.FindConflict((int)instance.Id, path);

            if (conflict == null)
            {
                return true;
            }

            context.MessageFormatter.AppendArgument("path", path);
            context.MessageFormatter.AppendArgument("relationship", conflict.Relationship);
            context.MessageFormatter.AppendArgument("name", conflict.Name);
            context.MessageFormatter.AppendArgument("conflictPath", conflict.Path);

            return false;
        }
    }
}
