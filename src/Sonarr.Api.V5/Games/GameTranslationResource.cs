using NzbDrone.Core.Languages;
using NzbDrone.Core.Tv;

namespace Sonarr.Api.V5.Games
{
    public class GameTranslationResource
    {
        public Language? Language { get; set; }
        public string? Title { get; set; }
        public string? Overview { get; set; }
    }

    public static class GameTranslationResourceMapper
    {
        public static GameTranslationResource ToResource(this GameTranslation model)
        {
            return new GameTranslationResource
            {
                Language = model.Language,
                Title = model.Title,
                Overview = model.Overview
            };
        }

        public static List<GameTranslationResource> ToResource(this IEnumerable<GameTranslation> models)
        {
            return models.Select(ToResource).ToList();
        }
    }
}
