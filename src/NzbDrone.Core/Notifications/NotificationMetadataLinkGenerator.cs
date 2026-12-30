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

    public static List<NotificationMetadataLink> GenerateLinks(Game game)
    {
        if (game == null || game.TitleSlug.IsNullOrWhiteSpace())
        {
            return [];
        }

        return [new NotificationMetadataLink("IGDB", GetIgdbUrl(game))];
    }
}
