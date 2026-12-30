using System.Collections.Generic;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Notifications;

public static class NotificationMetadataLinkGenerator
{
    public static string GetIgdbUrl(Game game)
    {
        return $"https://www.igdb.com/games/{game.TitleSlug}";
    }

    public static List<NotificationMetadataLink> GenerateLinks(Game game, IEnumerable<int> metadataLinks)
    {
        var links = new List<NotificationMetadataLink>();

        if (game == null)
        {
            return links;
        }

        foreach (var link in metadataLinks)
        {
            var linkType = (MetadataLinkType)link;

            if (linkType == MetadataLinkType.Imdb && game.ImdbId.IsNotNullOrWhiteSpace())
            {
                links.Add(new NotificationMetadataLink(MetadataLinkType.Imdb, "IMDb", $"https://www.imdb.com/title/{game.ImdbId}"));
            }

            if (linkType == MetadataLinkType.Igdb && game.TitleSlug.IsNotNullOrWhiteSpace())
            {
                links.Add(new NotificationMetadataLink(MetadataLinkType.Igdb, "IGDB", GetIgdbUrl(game)));
            }

            if (linkType == MetadataLinkType.Tvmaze && game.TvMazeId > 0)
            {
                links.Add(new NotificationMetadataLink(MetadataLinkType.Tvmaze, "TVMaze", $"http://www.tvmaze.com/shows/{game.TvMazeId}/_"));
            }
        }

        return links;
    }
}
