using System.Collections.Generic;
using System.Linq;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Platforms;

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
    private readonly IPlatformService _platformService;

    public LocalContentCustomFormatCalculationService(IBuildFileNames fileNameBuilder, ICustomFormatCalculationService formatCalculator, IPlatformService platformService)
    {
        _fileNameBuilder = fileNameBuilder;
        _formatCalculator = formatCalculator;
        _platformService = platformService;
    }

    public List<CustomFormat> ParseContentCustomFormats(LocalContent localContent)
    {
        var fileNameUsedForCustomFormatCalculation = _fileNameBuilder.BuildFileName(localContent.Contents.First(), localContent.Game, localContent.ToContentFile());
        return _formatCalculator.ParseCustomFormat(localContent, fileNameUsedForCustomFormatCalculation);
    }

    public void UpdateContentCustomFormats(LocalContent localContent)
    {
        localContent.CustomFormats = ParseContentCustomFormats(localContent);
        localContent.CustomFormatScore = _platformService.GetById(localContent.PlatformId).PreferenceProfile.CalculateCustomFormatScore(localContent.CustomFormats);
    }
}
