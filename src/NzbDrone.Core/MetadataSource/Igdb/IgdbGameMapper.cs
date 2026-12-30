using System;
using System.Collections.Generic;
using System.Linq;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.MediaCover;
using NzbDrone.Core.MetadataSource.Igdb.Resource;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Platforms;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.MetadataSource.Igdb;

public static class IgdbGameMapper
{
    // A Content is found again by its number (ADR 0005), which must not move when IGDB adds a DLC.
    // A DLC therefore takes its IGDB identifier, and the base game 0, which IGDB never gives.
    private const int BaseGameNumber = 0;

    private const string FullDateFormat = "YYYYMMDD";
    private const string CancelledStatus = "Cancelled";
    private const string DelistedStatus = "Delisted";

    // Covers are no longer resized locally (#49): ask for the size that is displayed
    private const string CoverSize = "cover_big_2x";
    private const string ArtworkSize = "1080p";

    public static Game MapGame(IgdbGameResource entry, IEnumerable<Platform> platforms)
    {
        return new Game
        {
            IgdbId = entry.Id,
            Title = entry.Name,
            CleanTitle = entry.Name.CleanGameTitle(),
            SortTitle = Parser.Parser.NormalizeTitle(entry.Name).ToLower(),
            TitleSlug = entry.Slug,
            Overview = entry.Summary,
            Year = entry.FirstReleaseDate.HasValue ? ToDate(entry.FirstReleaseDate.Value).Year : 0,
            Genres = entry.Genres.SelectList(g => g.Name),
            Network = entry.InvolvedCompanies.FirstOrDefault(c => c.Publisher)?.Company.Name,
            Ratings = MapRatings(entry),
            Status = MapStatus(entry),
            Images = MapImages(entry),
            Ports = platforms.SelectList(p => new Port { PlatformId = p.Id, Title = p.Name, Monitored = true }),
            Monitored = true
        };
    }

    // The first entry is the one that brings the Platform: the Game, or else its closest port
    public static Content MapBaseGame(Platform platform, List<IgdbGameResource> entries)
    {
        return MapContent(platform, entries.First(), BaseGameNumber, entries.SelectMany(e => e.ReleaseDates));
    }

    public static Content MapDlc(Platform platform, IgdbGameResource entry)
    {
        return MapContent(platform, entry, entry.Id, entry.ReleaseDates);
    }

    private static Content MapContent(Platform platform, IgdbGameResource entry, int contentNumber, IEnumerable<IgdbReleaseDateResource> releaseDates)
    {
        return new Content
        {
            IgdbId = entry.Id,
            PlatformId = platform.Id,
            ContentNumber = contentNumber,
            Title = entry.Name,
            Overview = entry.Summary,
            ReleaseDate = MapReleaseDate(platform, releaseDates),
            Ratings = MapRatings(entry)
        };
    }

    private static DateTime? MapReleaseDate(Platform platform, IEnumerable<IgdbReleaseDateResource> releaseDates)
    {
        // IGDB gives 31 December for a year alone. Only the formats YYYYMMDD, YYYY and TBD were
        // measured (2026-12-30): any other one is taken for an incomplete date.
        return releaseDates
            .Where(d => platform.IgdbIds.Contains(d.Platform))
            .Where(d => d.Date.HasValue && d.DateFormat?.Format == FullDateFormat)
            .Where(d => d.Status?.Name != CancelledStatus)
            .Select(d => (DateTime?)ToDate(d.Date.Value))
            .Min();
    }

    private static DateTime ToDate(long timestamp)
    {
        return DateTimeOffset.FromUnixTimeSeconds(timestamp).UtcDateTime;
    }

    // IGDB rates out of 100, the interface out of 10
    private static Ratings MapRatings(IgdbGameResource entry)
    {
        return new Ratings
        {
            Votes = entry.TotalRatingCount,
            Value = Math.Round(entry.TotalRating / 10, 1)
        };
    }

    // IGDB leaves the status out for a game released normally
    private static GameStatusType MapStatus(IgdbGameResource entry)
    {
        if (entry.GameStatus?.Status is CancelledStatus or DelistedStatus)
        {
            return GameStatusType.Ended;
        }

        var isReleased = entry.FirstReleaseDate.HasValue && ToDate(entry.FirstReleaseDate.Value) <= DateTime.UtcNow;

        return isReleased ? GameStatusType.Continuing : GameStatusType.Upcoming;
    }

    // MediaCoverService stores one file per type, so a single artwork is enough
    private static List<MediaCover.MediaCover> MapImages(IgdbGameResource entry)
    {
        var images = new List<MediaCover.MediaCover>();

        if (entry.Cover != null)
        {
            images.Add(new MediaCover.MediaCover(MediaCoverTypes.Poster, ImageUrl(CoverSize, entry.Cover)));
        }

        if (entry.Artworks.Any())
        {
            images.Add(new MediaCover.MediaCover(MediaCoverTypes.Fanart, ImageUrl(ArtworkSize, entry.Artworks.First())));
        }

        return images;
    }

    private static string ImageUrl(string size, IgdbImageResource image)
    {
        return $"https://images.igdb.com/igdb/image/upload/t_{size}/{image.ImageId}.jpg";
    }
}
