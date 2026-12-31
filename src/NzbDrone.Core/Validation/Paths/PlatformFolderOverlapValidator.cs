using FluentValidation.Validators;
using NzbDrone.Core.Platforms;

namespace NzbDrone.Core.Validation.Paths
{
    // For a folder whose content GameARR deletes: it must have nothing in common with the folder of a Platform
    public class PlatformFolderOverlapValidator : PropertyValidator
    {
        private readonly IPlatformFolderService _platformFolderService;

        public PlatformFolderOverlapValidator(IPlatformFolderService platformFolderService)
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

            var path = context.PropertyValue.ToString();
            var overlap = _platformFolderService.FindOverlap(path);

            if (overlap == null)
            {
                return true;
            }

            context.MessageFormatter.AppendArgument("path", path);
            context.MessageFormatter.AppendArgument("relationship", overlap.Relationship);
            context.MessageFormatter.AppendArgument("name", overlap.Name);
            context.MessageFormatter.AppendArgument("conflictPath", overlap.Path);

            return false;
        }
    }
}
