using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using FluentValidation.Results;

namespace NzbDrone.Core.Organizer
{
    public interface IFilenameValidationService
    {
        ValidationFailure ValidateStandardFilename(SampleResult sampleResult);
    }

    public class FileNameValidationService : IFilenameValidationService
    {
        private const string ERROR_MESSAGE = "Produces invalid file names";

        private static readonly Regex NumberRegex = new(@"\d+", RegexOptions.Compiled);

        // Two contents of a game must never share a file name: it carries the number of the content
        public ValidationFailure ValidateStandardFilename(SampleResult sampleResult)
        {
            var fileName = sampleResult.FileName.Split(Path.DirectorySeparatorChar).Last();
            var numbers = NumberRegex.Matches(fileName).Select(m => m.Value.TrimStart('0')).ToList();
            var contentNumbers = sampleResult.Episodes.Select(e => e.ContentNumber).ToList();

            // A range only names its first and last numbers
            var isValid = contentNumbers.Any() &&
                          numbers.Contains(contentNumbers.Min().ToString()) &&
                          numbers.Contains(contentNumbers.Max().ToString());

            return isValid ? null : new ValidationFailure("StandardContentFormat", ERROR_MESSAGE);
        }
    }
}
