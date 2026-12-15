using System;
using System.Collections.Generic;
using System.Linq;
using Dapper;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Datastore.Migration;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.Datastore.Migration;

[TestFixture]
public class remove_scene_numberingFixture : MigrationTest<remove_scene_numbering>
{
    [Test]
    public void should_remove_scene_numbering_columns_and_keep_existing_rows()
    {
        var db = WithDapperMigrationTestDb(c =>
        {
            c.Insert.IntoTable("Series").Row(new
            {
                TvdbId = 1,
                TmdbId = 0,
                Title = "Title",
                CleanTitle = "title",
                TitleSlug = "title",
                Status = 1,
                Images = "[]",
                Path = "/series/1",
                Monitored = true,
                SeasonFolder = true,
                Runtime = 0,
                SeriesType = 0,
                UseSceneNumbering = true,
                TvRageId = 0,
                TvMazeId = 0,
                OriginalLanguage = 1,
                MonitorNewItems = 0,
                MalIds = "[]",
                AniListIds = "[]"
            });

            c.Insert.IntoTable("Episodes").Row(new
            {
                TvdbId = 1,
                SeriesId = 1,
                SeasonNumber = 2,
                EpisodeNumber = 3,
                Title = "Episode",
                Runtime = 0,
                Monitored = true,
                SceneSeasonNumber = 1,
                SceneEpisodeNumber = 2,
                SceneAbsoluteEpisodeNumber = 3,
                UnverifiedSceneNumbering = true
            });
        });

        var series = (IDictionary<string, object>)db.Query("SELECT * FROM \"Series\"").Single();
        series.Keys.Should().NotContain("UseSceneNumbering");
        series["Title"].Should().Be("Title");

        var episode = (IDictionary<string, object>)db.Query("SELECT * FROM \"Episodes\"").Single();
        episode.Keys.Should().NotContain(new[]
        {
            "SceneSeasonNumber",
            "SceneEpisodeNumber",
            "SceneAbsoluteEpisodeNumber",
            "UnverifiedSceneNumbering"
        });
        Convert.ToInt32(episode["SeasonNumber"]).Should().Be(2);
        Convert.ToInt32(episode["EpisodeNumber"]).Should().Be(3);
    }
}
