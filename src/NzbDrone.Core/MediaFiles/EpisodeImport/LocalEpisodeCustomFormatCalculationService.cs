using System.Collections.Generic;
using System.IO;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles.EpisodeImport;

public interface ILocalEpisodeCustomFormatCalculationService
{
    public List<CustomFormat> ParseEpisodeCustomFormats(LocalContent localContent);
    public void UpdateEpisodeCustomFormats(LocalContent localContent);
}

public class LocalEpisodeCustomFormatCalculationService : ILocalEpisodeCustomFormatCalculationService
{
    private readonly IBuildFileNames _fileNameBuilder;
    private readonly ICustomFormatCalculationService _formatCalculator;

    public LocalEpisodeCustomFormatCalculationService(IBuildFileNames fileNameBuilder, ICustomFormatCalculationService formatCalculator)
    {
        _fileNameBuilder = fileNameBuilder;
        _formatCalculator = formatCalculator;
    }

    public List<CustomFormat> ParseEpisodeCustomFormats(LocalContent localContent)
    {
        var fileNameUsedForCustomFormatCalculation = _fileNameBuilder.BuildFileName(localContent.Contents, localContent.Game, localContent.ToEpisodeFile());
        return _formatCalculator.ParseCustomFormat(localContent, fileNameUsedForCustomFormatCalculation);
    }

    public void UpdateEpisodeCustomFormats(LocalContent localContent)
    {
        var fileNameUsedForCustomFormatCalculation = _fileNameBuilder.BuildFileName(localContent.Contents, localContent.Game, localContent.ToEpisodeFile());
        localContent.CustomFormats = _formatCalculator.ParseCustomFormat(localContent, fileNameUsedForCustomFormatCalculation);
        localContent.FileNameUsedForCustomFormatCalculation = fileNameUsedForCustomFormatCalculation;
        localContent.CustomFormatScore = localContent.Game.QualityProfile?.Value.CalculateCustomFormatScore(localContent.CustomFormats) ?? 0;

        localContent.OriginalFileNameCustomFormats = _formatCalculator.ParseCustomFormat(localContent, Path.GetFileName(localContent.Path));
        localContent.OriginalFileNameCustomFormatScore = localContent.Game.QualityProfile?.Value.CalculateCustomFormatScore(localContent.OriginalFileNameCustomFormats) ?? 0;
    }
}
