using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using FluentValidation;
using FluentValidation.Validators;
using NzbDrone.Common.Extensions;

namespace NzbDrone.Core.Organizer
{
    public static class FileNameValidation
    {
        private static readonly char[] FolderSeparators = ['\\', '/'];

        private static readonly Regex OriginalTokenRegex = new Regex(@"(\{original[- ._](?:title|filename)\})",
                                                                            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        public static IRuleBuilderOptions<T, string> ValidContentFormat<T>(this IRuleBuilder<T, string> ruleBuilder)
        {
            ruleBuilder.SetValidator(new NotEmptyValidator(null));
            ruleBuilder.SetValidator(new IllegalCharactersValidator());
            ruleBuilder.SetValidator(new FolderSeparatorValidator());

            return ruleBuilder.SetValidator(new ValidContentFormatValidator());
        }

        public static bool IsValidContentFormat(string format)
        {
            return HasGameTitle(format) && !HasFolderSeparator(format);
        }

        // The name of a file must tell which game it holds
        public static bool HasGameTitle(string format)
        {
            return format.IsNotNullOrWhiteSpace() &&
                   (FileNameBuilder.GameTitleRegex.IsMatch(format) || OriginalTokenRegex.IsMatch(format));
        }

        // A game goes directly in the folder of its platform
        public static bool HasFolderSeparator(string format)
        {
            return format != null && format.IndexOfAny(FolderSeparators) >= 0;
        }

        public static IRuleBuilderOptions<T, string> ValidCustomColonReplacement<T>(this IRuleBuilder<T, string> ruleBuilder)
        {
            ruleBuilder.SetValidator(new IllegalColonCharactersValidator());

            return ruleBuilder.SetValidator(new IllegalCharactersValidator());
        }
    }

    public class ValidContentFormatValidator : PropertyValidator
    {
        protected override string GetDefaultMessageTemplate() => "Must contain game title OR Original Title";

        protected override bool IsValid(PropertyValidatorContext context)
        {
            return FileNameValidation.HasGameTitle(context.PropertyValue as string);
        }
    }

    public class FolderSeparatorValidator : PropertyValidator
    {
        protected override string GetDefaultMessageTemplate() => "Must not contain \\ or /: a game goes directly in the folder of its platform";

        protected override bool IsValid(PropertyValidatorContext context)
        {
            return !FileNameValidation.HasFolderSeparator(context.PropertyValue as string);
        }
    }

    public class IllegalCharactersValidator : PropertyValidator
    {
        private static readonly char[] InvalidPathChars = Path.GetInvalidPathChars();

        protected override string GetDefaultMessageTemplate() => "Contains illegal characters: {InvalidCharacters}";

        protected override bool IsValid(PropertyValidatorContext context)
        {
            var value = context.PropertyValue as string;
            if (value.IsNullOrWhiteSpace())
            {
                return true;
            }

            var invalidCharacters = InvalidPathChars.Where(i => value!.IndexOf(i) >= 0).ToList();

            if (invalidCharacters.Any())
            {
                context.MessageFormatter.AppendArgument("InvalidCharacters", string.Join("", invalidCharacters));
                return false;
            }

            return true;
        }
    }

    public class IllegalColonCharactersValidator : PropertyValidator
    {
        private static readonly string[] InvalidPathChars = FileNameBuilder.BadCharacters.Concat(new[] { ":" }).ToArray();

        protected override string GetDefaultMessageTemplate() => "Contains illegal characters: {InvalidCharacters}";

        protected override bool IsValid(PropertyValidatorContext context)
        {
            var value = context.PropertyValue as string;

            if (value.IsNullOrWhiteSpace())
            {
                return true;
            }

            var invalidCharacters = InvalidPathChars.Where(i => value!.IndexOf(i, StringComparison.Ordinal) >= 0).ToList();

            if (invalidCharacters.Any())
            {
                context.MessageFormatter.AppendArgument("InvalidCharacters", string.Join("", invalidCharacters));
                return false;
            }

            return true;
        }
    }
}
