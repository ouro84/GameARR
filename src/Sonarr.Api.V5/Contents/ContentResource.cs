using System.Text.Json.Serialization;
using NzbDrone.Core.MediaCover;
using NzbDrone.Core.Tv;
using Sonarr.Api.V5.ContentFiles;
using Sonarr.Api.V5.Games;
using Sonarr.Http.REST;
using Swashbuckle.AspNetCore.Annotations;

namespace Sonarr.Api.V5.Contents
{
    public class ContentResource : RestResource
    {
        public int GameId { get; set; }
        public int TvdbId { get; set; }
        public int ContentFileId { get; set; }
        public int PlatformId { get; set; }
        public int ContentNumber { get; set; }
        public string? Title { get; set; }
        public DateTime? ReleaseDate { get; set; }
        public DateTime? LastSearchTime { get; set; }
        public int Runtime { get; set; }
        public string? Overview { get; set; }
        public ContentFileResource? ContentFile { get; set; }
        public bool HasFile { get; set; }
        public bool Monitored { get; set; }
        public DateTime? EndTime { get; set; }
        public DateTime? GrabDate { get; set; }
        public GameResource? Game { get; set; }
        public List<MediaCover>? Images { get; set; }

        // Hiding this so people don't think its usable (only used to set the initial state)
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [SwaggerIgnore]
        public bool Grabbed { get; set; }
    }

    public static class ContentResourceMapper
    {
        public static ContentResource ToResource(this Content model)
        {
            return new ContentResource
            {
                Id = model.Id,

                GameId = model.GameId,
                TvdbId = model.TvdbId,
                ContentFileId = model.EpisodeFileId,
                PlatformId = model.PlatformId,
                ContentNumber = model.ContentNumber,
                Title = model.Title,
                ReleaseDate = model.ReleaseDate,
                Runtime = model.Runtime,
                Overview = model.Overview,
                LastSearchTime = model.LastSearchTime,

                // ContentFile

                HasFile = model.HasFile,
                Monitored = model.Monitored
            };
        }

        public static List<ContentResource> ToResource(this IEnumerable<Content> models)
        {
            return models.Select(ToResource).ToList();
        }
    }
}
