using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Parser.Model;
using Sonarr.Api.V5.CustomFormats;
using Sonarr.Api.V5.Games;
using Sonarr.Http.REST;

namespace Sonarr.Api.V5.Blocklist;

public class BlocklistResource : RestResource
{
    public int GameId { get; set; }
    public required List<int> ContentIds { get; set; }
    public required string SourceTitle { get; set; }
    public required List<Language> Languages { get; set; }
    public ReleaseCriteria? Criteria { get; set; }
    public required List<CustomFormatResource> CustomFormats { get; set; }
    public DateTime Date { get; set; }
    public DownloadProtocol Protocol { get; set; }
    public string? Indexer { get; set; }
    public string? Message { get; set; }
    public string? Source { get; set; }

    public required GameResource Game { get; set; }
}

public static class BlocklistResourceMapper
{
    public static BlocklistResource MapToResource(this NzbDrone.Core.Blocklisting.Blocklist model, ICustomFormatCalculationService formatCalculator)
    {
        return new BlocklistResource
        {
            Id = model.Id,
            GameId = model.GameId,
            ContentIds = model.ContentIds,
            SourceTitle = model.SourceTitle,
            Languages = model.Languages,
            Criteria = model.Criteria,
            CustomFormats = formatCalculator.ParseCustomFormat(model, model.Game).ToResource(false),
            Date = model.Date,
            Protocol = model.Protocol,
            Indexer = model.Indexer,
            Message = model.Message,
            Source = model.Source,
            Game = model.Game.ToResource()
        };
    }
}
