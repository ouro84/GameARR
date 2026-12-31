using System.Collections.Generic;
using Newtonsoft.Json;

namespace NzbDrone.Core.MetadataSource.Igdb.Resource;

// An entry of the IGDB "games" endpoint: a Game, but also a port, a DLC or a mod (see IgdbGameTypes).
// IGDB leaves out the fields that have no value.
public class IgdbGameResource
{
    public int Id { get; set; }
    public string Name { get; set; }

    [JsonProperty("alternative_names")]
    public List<IgdbAlternativeNameResource> AlternativeNames { get; set; } = [];

    [JsonProperty("game_localizations")]
    public List<IgdbGameLocalizationResource> GameLocalizations { get; set; } = [];

    public string Slug { get; set; }
    public string Summary { get; set; }

    [JsonProperty("first_release_date")]
    public long? FirstReleaseDate { get; set; }

    [JsonProperty("total_rating")]
    public decimal TotalRating { get; set; }

    [JsonProperty("total_rating_count")]
    public int TotalRatingCount { get; set; }

    [JsonProperty("parent_game")]
    public int? ParentGame { get; set; }

    [JsonProperty("version_parent")]
    public int? VersionParent { get; set; }

    [JsonProperty("game_type")]
    public IgdbGameTypeResource GameType { get; set; }

    [JsonProperty("game_status")]
    public IgdbGameStatusResource GameStatus { get; set; }

    public IgdbImageResource Cover { get; set; }
    public List<IgdbImageResource> Artworks { get; set; } = [];
    public List<IgdbGenreResource> Genres { get; set; } = [];

    [JsonProperty("involved_companies")]
    public List<IgdbInvolvedCompanyResource> InvolvedCompanies { get; set; } = [];

    public List<IgdbPlatformResource> Platforms { get; set; } = [];

    [JsonProperty("release_dates")]
    public List<IgdbReleaseDateResource> ReleaseDates { get; set; } = [];
}

public class IgdbAlternativeNameResource
{
    public string Name { get; set; }

    // Says what the name is: "Alternative title", "Acronym", "Windows Executable"...
    public string Comment { get; set; }
}

public class IgdbGameLocalizationResource
{
    public string Name { get; set; }
}

public class IgdbGameTypeResource
{
    public int Id { get; set; }
}

public class IgdbGameStatusResource
{
    public string Status { get; set; }
}

public class IgdbImageResource
{
    [JsonProperty("image_id")]
    public string ImageId { get; set; }
}

public class IgdbGenreResource
{
    public string Name { get; set; }
}

public class IgdbInvolvedCompanyResource
{
    public IgdbCompanyResource Company { get; set; }
    public bool Publisher { get; set; }
}

public class IgdbCompanyResource
{
    public string Name { get; set; }
}

public class IgdbPlatformResource
{
    public int Id { get; set; }
}

public class IgdbReleaseDateResource
{
    public long? Date { get; set; }
    public int Platform { get; set; }

    [JsonProperty("date_format")]
    public IgdbDateFormatResource DateFormat { get; set; }

    public IgdbReleaseStatusResource Status { get; set; }
}

public class IgdbDateFormatResource
{
    public string Format { get; set; }
}

public class IgdbReleaseStatusResource
{
    public string Name { get; set; }
}
