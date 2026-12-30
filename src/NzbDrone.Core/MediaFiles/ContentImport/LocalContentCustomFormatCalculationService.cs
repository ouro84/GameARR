using System.Collections.Generic;
using System.IO;
using System.Linq;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles.ContentImport;

public interface ILocalContentCustomFormatCalculationService
{
    public List<CustomFormat> ParseContentCustomFormats(LocalContent localContent);
    public void UpdateContentCustomFormats(LocalContent localContent);
}

public class LocalContentCustomFormatCalculationService : ILocalContentCustomFormatCalculationService
{
    private readonly IBuildFileNames _fileNameBuilder;
    private readonly ICustomFormatCalculationService _formatCalculator;

    public LocalContentCustomFormatCalculationService(IBuildFileNames fileNameBuilder, ICustomFormatCalculationService formatCalculator)
    {
        _fileNameBuilder = fileNameBuilder;
        _formatCalculator = formatCalculator;
    }

    public List<CustomFormat> ParseContentCustomFormats(LocalContent localContent)
    {
        var fileNameUsedForCustomFormatCalculation = _fileNameBuilder.BuildFileName(localContent.Contents.First(), localContent.Game, localContent.ToContentFile());
        return _formatCalculator.ParseCustomFormat(localContent, fileNameUsedForCustomFormatCalculation);
    }

    public void UpdateContentCustomFormats(LocalContent localContent)
    {
        var fileNameUsedForCustomFormatCalculation = _fileNameBuilder.BuildFileName(localContent.Contents.First(), localContent.Game, localContent.ToContentFile());
        localContent.CustomFormats = _formatCalculator.ParseCustomFormat(localContent, fileNameUsedForCustomFormatCalculation);
        localContent.FileNameUsedForCustomFormatCalculation = fileNameUsedForCustomFormatCalculation;
        localContent.CustomFormatScore = localContent.Game.QualityProfile?.Value.CalculateCustomFormatScore(localContent.CustomFormats) ?? 0;

        localContent.OriginalFileNameCustomFormats = _formatCalculator.ParseCustomFormat(localContent, Path.GetFileName(localContent.Path));
        localContent.OriginalFileNameCustomFormatScore = localContent.Game.QualityProfile?.Value.CalculateCustomFormatScore(localContent.OriginalFileNameCustomFormats) ?? 0;
    }
}
