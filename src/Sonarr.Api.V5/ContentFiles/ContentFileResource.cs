using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Profiles.Preferences;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Tv;
using Sonarr.Api.V5.CustomFormats;
using Sonarr.Http.REST;

namespace Sonarr.Api.V5.ContentFiles
{
    public class ContentFileResource : RestResource
    {
        public int GameId { get; set; }
        public int PlatformId { get; set; }
        public string? RelativePath { get; set; }
        public string? Path { get; set; }
        public long Size { get; set; }
        public DateTime DateAdded { get; set; }
        public string? SceneName { get; set; }
        public string? ReleaseGroup { get; set; }
        public List<Language> Languages { get; set; } = [];
        public QualityModel? Quality { get; set; }

        // Null when the release of the file is not known
        public ReleaseCriteria? Criteria { get; set; }
        public List<CustomFormatResource> CustomFormats { get; set; } = [];
        public int CustomFormatScore { get; set; }
        public int? IndexerFlags { get; set; }
        public MediaInfoResource? MediaInfo { get; set; }

        public bool QualityCutoffNotMet { get; set; }
    }

    public static class ContentFileResourceMapper
    {
        public static ContentFileResource ToResource(this ContentFile model, Game game, PreferenceProfile profile, IUpgradableSpecification upgradableSpecification, ICustomFormatCalculationService formatCalculationService)
        {
            model.Game = game;
            var customFormats = formatCalculationService?.ParseCustomFormat(model, model.Game) ?? [];
            var customFormatScore = profile.CalculateCustomFormatScore(customFormats);

            return new ContentFileResource
            {
                Id = model.Id,

                GameId = model.GameId,
                PlatformId = model.PlatformId,
                RelativePath = model.RelativePath,
                Path = Path.Combine(game.Path, model.RelativePath),
                Size = model.Size,
                DateAdded = model.DateAdded,
                SceneName = model.SceneName,
                ReleaseGroup = model.ReleaseGroup,
                Languages = model.Languages,
                Quality = model.Quality,
                Criteria = model.Criteria,
                MediaInfo = model.MediaInfo.ToResource(model.SceneName),
                QualityCutoffNotMet = upgradableSpecification.CutoffNotMet(profile, model.Criteria),
                CustomFormats = customFormats.ToResource(false),
                CustomFormatScore = customFormatScore,
                IndexerFlags = (int)model.IndexerFlags,
            };
        }
    }
}
