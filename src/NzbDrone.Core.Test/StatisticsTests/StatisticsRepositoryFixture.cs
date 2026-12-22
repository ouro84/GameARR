using System;
using System.Collections.Generic;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Profiles;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Statistics;
using NzbDrone.Core.Tags;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.StatisticsTests;

[TestFixture]
public class StatisticsRepositoryFixture : DbTest<StatisticsRepository, Game>
{
    private int _nextTvdbId = 1;
    private int _nextContentNumber = 1;
    private int _nextContentFileNumber = 1;
    private int _nextQualityProfileNumber = 1;

    private Game GivenGame(bool monitored = true,
                               GameStatusType status = GameStatusType.Continuing,
                               int qualityProfileId = 1,
                               string path = null,
                               HashSet<int> tags = null)
    {
        var tvdbId = _nextTvdbId++;

        var game = Builder<Game>.CreateNew()
                                    .With(s => s.TvdbId = tvdbId)
                                    .With(s => s.TitleSlug = $"title-slug-{tvdbId}")
                                    .With(s => s.Monitored = monitored)
                                    .With(s => s.Status = status)
                                    .With(s => s.QualityProfileId = qualityProfileId)
                                    .With(s => s.Path = (path ?? $"/tv/Title {tvdbId}").AsOsAgnostic())
                                    .With(s => s.Tags = tags ?? new HashSet<int>())
                                    .BuildNew();

        game.Id = Db.Insert(game).Id;

        return game;
    }

    private void GivenContent(int gameId, bool monitored = true, DateTime? releaseDate = null, int contentFileId = 0, int platformId = 1)
    {
        var content = Builder<Content>.CreateNew()
                                      .With(e => e.GameId = gameId)
                                      .With(e => e.PlatformId = platformId)
                                      .With(e => e.ContentNumber = _nextContentNumber++)
                                      .With(e => e.Monitored = monitored)
                                      .With(e => e.ReleaseDate = releaseDate)
                                      .With(e => e.EpisodeFileId = contentFileId)
                                      .BuildNew();

        Db.Insert(content);
    }

    private void GivenContentFile(int gameId, long size, Quality quality = null)
    {
        var contentFile = Builder<EpisodeFile>.CreateNew()
                                              .With(f => f.SeriesId = gameId)
                                              .With(f => f.RelativePath = $"Season 1\\Episode {_nextContentFileNumber++}.mkv")
                                              .With(f => f.Size = size)
                                              .With(f => f.Quality = new QualityModel(quality ?? Quality.HDTV720p))
                                              .With(f => f.Languages = new List<Language> { Language.English })
                                              .BuildNew();

        Db.Insert(contentFile);
    }

    private Tag GivenTag(string label)
    {
        var tag = new Tag { Label = label };

        tag.Id = Db.Insert(tag).Id;

        return tag;
    }

    private QualityProfile GivenQualityProfile()
    {
        var profile = Builder<QualityProfile>.CreateNew()
                                             .With(p => p.Name = $"Profile {_nextQualityProfileNumber++}")
                                             .With(p => p.Items = Qualities.QualityFixture.GetDefaultQualities())
                                             .With(p => p.FormatItems = new List<ProfileFormatItem>())
                                             .BuildNew();

        profile.Id = Db.Insert(profile).Id;

        return profile;
    }

    [Test]
    public void should_return_zeros_when_library_is_empty()
    {
        var stats = Subject.GetLibraryStatistics();

        stats.GameCount.Should().Be(0);
        stats.MonitoredGameCount.Should().Be(0);
        stats.CompletedGameCount.Should().Be(0);
        stats.PortCount.Should().Be(0);
        stats.CompletedPortCount.Should().Be(0);
        stats.ContinuingGameCount.Should().Be(0);
        stats.EndedGameCount.Should().Be(0);
        stats.UpcomingGameCount.Should().Be(0);
        stats.DeletedGameCount.Should().Be(0);
        stats.TotalContentCount.Should().Be(0);
        stats.MonitoredContentCount.Should().Be(0);
        stats.DownloadedContentCount.Should().Be(0);
        stats.MissingContentCount.Should().Be(0);
        stats.UnreleasedContentCount.Should().Be(0);
        stats.ContentFileCount.Should().Be(0);
        stats.SizeOnDisk.Should().Be(0);
        stats.QualityProfileStatistics.Should().BeEmpty();
        stats.QualityStatistics.Should().BeEmpty();
        stats.TagStatistics.Should().BeEmpty();
    }

    [Test]
    public void should_count_games_by_monitored_and_status()
    {
        GivenGame(monitored: true, status: GameStatusType.Continuing);
        GivenGame(monitored: false, status: GameStatusType.Ended);
        GivenGame(monitored: true, status: GameStatusType.Upcoming);
        GivenGame(monitored: false, status: GameStatusType.Deleted);

        var stats = Subject.GetLibraryStatistics();

        stats.GameCount.Should().Be(4);
        stats.MonitoredGameCount.Should().Be(2);
        stats.ContinuingGameCount.Should().Be(1);
        stats.EndedGameCount.Should().Be(1);
        stats.UpcomingGameCount.Should().Be(1);
        stats.DeletedGameCount.Should().Be(1);
    }

    [Test]
    public void should_count_completed_games()
    {
        var released = DateTime.UtcNow.AddDays(-5);
        var unreleased = DateTime.UtcNow.AddDays(5);

        var completeGame = GivenGame();
        var incompleteGame = GivenGame();
        GivenGame();

        GivenContent(completeGame.Id, monitored: true, releaseDate: released, contentFileId: 1);
        GivenContent(completeGame.Id, monitored: true, releaseDate: unreleased);
        GivenContent(incompleteGame.Id, monitored: true, releaseDate: released);

        var stats = Subject.GetLibraryStatistics();

        stats.GameCount.Should().Be(3);
        stats.CompletedGameCount.Should().Be(1);
    }

    [Test]
    public void should_count_every_port_including_platform_zero()
    {
        var game = GivenGame();
        var released = DateTime.UtcNow.AddDays(-5);

        GivenContent(game.Id, monitored: true, releaseDate: released, contentFileId: 1, platformId: 0);
        GivenContent(game.Id, monitored: true, releaseDate: released, contentFileId: 1, platformId: 1);
        GivenContent(game.Id, monitored: true, releaseDate: released, platformId: 2);

        var stats = Subject.GetLibraryStatistics();

        stats.PortCount.Should().Be(3);
        stats.CompletedPortCount.Should().Be(2);
    }

    [Test]
    public void should_count_contents()
    {
        var game = GivenGame();
        var released = DateTime.UtcNow.AddDays(-5);
        var unreleased = DateTime.UtcNow.AddDays(5);

        GivenContent(game.Id, monitored: true, releaseDate: released);
        GivenContent(game.Id, monitored: true, releaseDate: released, contentFileId: 1);
        GivenContent(game.Id, monitored: false, releaseDate: released);
        GivenContent(game.Id, monitored: true, releaseDate: unreleased);
        GivenContent(game.Id, monitored: true, releaseDate: null);

        var stats = Subject.GetLibraryStatistics();

        stats.TotalContentCount.Should().Be(5);
        stats.MonitoredContentCount.Should().Be(4);
        stats.DownloadedContentCount.Should().Be(1);
        stats.MissingContentCount.Should().Be(1);
        stats.UnreleasedContentCount.Should().Be(2);
    }

    [Test]
    public void should_not_count_unreleased_content_with_file_as_unreleased()
    {
        var game = GivenGame();

        GivenContent(game.Id, monitored: true, releaseDate: DateTime.UtcNow.AddDays(5), contentFileId: 1);

        var stats = Subject.GetLibraryStatistics();

        stats.DownloadedContentCount.Should().Be(1);
        stats.UnreleasedContentCount.Should().Be(0);
    }

    [Test]
    public void should_not_count_missing_content_when_game_is_unmonitored()
    {
        var game = GivenGame(monitored: false);

        GivenContent(game.Id, monitored: true, releaseDate: DateTime.UtcNow.AddDays(-5));

        var stats = Subject.GetLibraryStatistics();

        stats.TotalContentCount.Should().Be(1);
        stats.MissingContentCount.Should().Be(0);
    }

    [Test]
    public void should_not_count_missing_content_when_content_has_file()
    {
        var game = GivenGame();

        GivenContent(game.Id, monitored: true, releaseDate: DateTime.UtcNow.AddDays(-5), contentFileId: 1);

        var stats = Subject.GetLibraryStatistics();

        stats.MissingContentCount.Should().Be(0);
    }

    [Test]
    public void should_sum_content_file_count_and_size_on_disk()
    {
        var game = GivenGame();

        GivenContentFile(game.Id, 100);
        GivenContentFile(game.Id, 200);

        var stats = Subject.GetLibraryStatistics();

        stats.ContentFileCount.Should().Be(2);
        stats.SizeOnDisk.Should().Be(300);
    }

    [Test]
    public void should_count_games_and_files_per_quality_profile()
    {
        var profile1 = GivenQualityProfile();
        var profile2 = GivenQualityProfile();

        var game1 = GivenGame(qualityProfileId: profile1.Id);
        GivenGame(qualityProfileId: profile1.Id);

        GivenContentFile(game1.Id, 100);
        GivenContentFile(game1.Id, 200);

        var stats = Subject.GetLibraryStatistics();

        stats.QualityProfileStatistics.Should().HaveCount(2);

        var profile1Stats = stats.QualityProfileStatistics[0];
        profile1Stats.QualityProfileId.Should().Be(profile1.Id);
        profile1Stats.Name.Should().Be(profile1.Name);
        profile1Stats.GameCount.Should().Be(2);
        profile1Stats.ContentFileCount.Should().Be(2);
        profile1Stats.SizeOnDisk.Should().Be(300);

        var profile2Stats = stats.QualityProfileStatistics[1];
        profile2Stats.QualityProfileId.Should().Be(profile2.Id);
        profile2Stats.Name.Should().Be(profile2.Name);
        profile2Stats.GameCount.Should().Be(0);
        profile2Stats.ContentFileCount.Should().Be(0);
        profile2Stats.SizeOnDisk.Should().Be(0);
    }

    [Test]
    public void should_filter_game_counts_by_root_folder()
    {
        GivenGame(path: "/tv/Show 1".AsOsAgnostic());
        GivenGame(path: "/tv2/Show 2".AsOsAgnostic());
        GivenGame(path: "/films/Show 3".AsOsAgnostic());

        Subject.GetLibraryStatistics().GameCount.Should().Be(3);
        Subject.GetLibraryStatistics(new StatisticsFilter { RootFolderPaths = new List<string> { "/tv".AsOsAgnostic() } }).GameCount.Should().Be(1);
        Subject.GetLibraryStatistics(new StatisticsFilter { RootFolderPaths = new List<string> { "/tv/".AsOsAgnostic() } }).GameCount.Should().Be(1);
        Subject.GetLibraryStatistics(new StatisticsFilter { RootFolderPaths = new List<string> { "/music".AsOsAgnostic() } }).GameCount.Should().Be(0);
    }

    [Test]
    public void should_filter_content_and_file_counts_by_root_folder()
    {
        var game1 = GivenGame(path: "/tv/Show 1".AsOsAgnostic());
        var game2 = GivenGame(path: "/tv2/Show 2".AsOsAgnostic());

        GivenContent(game1.Id, monitored: true, releaseDate: DateTime.UtcNow.AddDays(-5));
        GivenContent(game2.Id, monitored: true, releaseDate: DateTime.UtcNow.AddDays(-5));

        GivenContentFile(game1.Id, 100, Quality.HDTV720p);
        GivenContentFile(game2.Id, 200, Quality.Bluray1080p);

        var stats = Subject.GetLibraryStatistics(new StatisticsFilter { RootFolderPaths = new List<string> { "/tv".AsOsAgnostic() } });

        stats.TotalContentCount.Should().Be(1);
        stats.MissingContentCount.Should().Be(1);
        stats.PortCount.Should().Be(1);
        stats.CompletedGameCount.Should().Be(0);
        stats.CompletedPortCount.Should().Be(0);
        stats.ContentFileCount.Should().Be(1);
        stats.SizeOnDisk.Should().Be(100);
        stats.QualityStatistics.Should().HaveCount(1);
        stats.QualityStatistics[0].Quality.Should().Be(Quality.HDTV720p);
    }

    [Test]
    public void should_keep_all_quality_profiles_when_filtering_by_root_folder()
    {
        var profile1 = GivenQualityProfile();
        var profile2 = GivenQualityProfile();

        var game1 = GivenGame(qualityProfileId: profile1.Id, path: "/tv/Show 1".AsOsAgnostic());
        var game2 = GivenGame(qualityProfileId: profile2.Id, path: "/tv2/Show 2".AsOsAgnostic());

        GivenContentFile(game1.Id, 100);
        GivenContentFile(game2.Id, 200);

        var stats = Subject.GetLibraryStatistics(new StatisticsFilter { RootFolderPaths = new List<string> { "/tv".AsOsAgnostic() } });

        stats.QualityProfileStatistics.Should().HaveCount(2);

        var profile1Stats = stats.QualityProfileStatistics[0];
        profile1Stats.GameCount.Should().Be(1);
        profile1Stats.ContentFileCount.Should().Be(1);
        profile1Stats.SizeOnDisk.Should().Be(100);

        var profile2Stats = stats.QualityProfileStatistics[1];
        profile2Stats.GameCount.Should().Be(0);
        profile2Stats.ContentFileCount.Should().Be(0);
        profile2Stats.SizeOnDisk.Should().Be(0);
    }

    [Test]
    public void should_count_games_and_files_per_tag()
    {
        var hdTag = GivenTag("hd");
        var fourKTag = GivenTag("4k");
        GivenTag("unused");

        var game1 = GivenGame(tags: new HashSet<int> { hdTag.Id });
        var game2 = GivenGame(tags: new HashSet<int> { hdTag.Id, fourKTag.Id });
        GivenGame();

        GivenContentFile(game1.Id, 100);
        GivenContentFile(game2.Id, 200);

        var stats = Subject.GetLibraryStatistics();

        stats.TagStatistics.Should().HaveCount(3);

        var fourKStats = stats.TagStatistics[0];
        fourKStats.Label.Should().Be("4k");
        fourKStats.GameCount.Should().Be(1);
        fourKStats.ContentFileCount.Should().Be(1);
        fourKStats.SizeOnDisk.Should().Be(200);

        var hdStats = stats.TagStatistics[1];
        hdStats.Label.Should().Be("hd");
        hdStats.GameCount.Should().Be(2);
        hdStats.ContentFileCount.Should().Be(2);
        hdStats.SizeOnDisk.Should().Be(300);

        var unusedStats = stats.TagStatistics[2];
        unusedStats.Label.Should().Be("unused");
        unusedStats.GameCount.Should().Be(0);
        unusedStats.ContentFileCount.Should().Be(0);
        unusedStats.SizeOnDisk.Should().Be(0);
    }

    [Test]
    public void should_keep_all_tags_when_filtering_by_root_folder()
    {
        var tag = GivenTag("hd");

        var game1 = GivenGame(path: "/tv/Show 1".AsOsAgnostic(), tags: new HashSet<int> { tag.Id });
        var game2 = GivenGame(path: "/tv2/Show 2".AsOsAgnostic(), tags: new HashSet<int> { tag.Id });

        GivenContentFile(game1.Id, 100);
        GivenContentFile(game2.Id, 200);

        var stats = Subject.GetLibraryStatistics(new StatisticsFilter { RootFolderPaths = new List<string> { "/tv".AsOsAgnostic() } });

        stats.TagStatistics.Should().HaveCount(1);
        stats.TagStatistics[0].GameCount.Should().Be(1);
        stats.TagStatistics[0].ContentFileCount.Should().Be(1);
        stats.TagStatistics[0].SizeOnDisk.Should().Be(100);
    }

    [Test]
    public void should_filter_by_monitored()
    {
        var monitored = GivenGame(monitored: true);
        var unmonitored = GivenGame(monitored: false);

        GivenContentFile(monitored.Id, 100);
        GivenContentFile(unmonitored.Id, 200);

        var stats = Subject.GetLibraryStatistics(new StatisticsFilter { Monitored = true });

        stats.GameCount.Should().Be(1);
        stats.ContentFileCount.Should().Be(1);
        stats.SizeOnDisk.Should().Be(100);
    }

    [Test]
    public void should_filter_by_quality_profile()
    {
        var profile1 = GivenQualityProfile();
        var profile2 = GivenQualityProfile();

        var game1 = GivenGame(qualityProfileId: profile1.Id);
        var game2 = GivenGame(qualityProfileId: profile2.Id);

        GivenContentFile(game1.Id, 100);
        GivenContentFile(game2.Id, 200);

        var stats = Subject.GetLibraryStatistics(new StatisticsFilter { QualityProfileIds = new List<int> { profile2.Id } });

        stats.GameCount.Should().Be(1);
        stats.ContentFileCount.Should().Be(1);
        stats.SizeOnDisk.Should().Be(200);
    }

    [Test]
    public void should_filter_by_tag()
    {
        var tag = GivenTag("4k");
        var otherTag = GivenTag("kids");

        var tagged = GivenGame(tags: new HashSet<int> { tag.Id });
        var otherTagged = GivenGame(tags: new HashSet<int> { otherTag.Id });
        GivenGame();

        GivenContentFile(tagged.Id, 100);
        GivenContentFile(otherTagged.Id, 200);

        var stats = Subject.GetLibraryStatistics(new StatisticsFilter { TagIds = new List<int> { tag.Id } });

        stats.GameCount.Should().Be(1);
        stats.ContentFileCount.Should().Be(1);
        stats.SizeOnDisk.Should().Be(100);

        stats.TagStatistics.Should().HaveCount(2);
        stats.TagStatistics[0].Label.Should().Be("4k");
        stats.TagStatistics[0].GameCount.Should().Be(1);
        stats.TagStatistics[1].Label.Should().Be("kids");
        stats.TagStatistics[1].GameCount.Should().Be(0);
    }

    [Test]
    public void should_filter_by_multiple_root_folders()
    {
        var game1 = GivenGame(path: "/tv/Show 1".AsOsAgnostic());
        var game2 = GivenGame(path: "/films/Show 2".AsOsAgnostic());
        GivenGame(path: "/tv2/Show 3".AsOsAgnostic());

        GivenContentFile(game1.Id, 100);
        GivenContentFile(game2.Id, 200);

        var stats = Subject.GetLibraryStatistics(new StatisticsFilter
        {
            RootFolderPaths = new List<string> { "/tv".AsOsAgnostic(), "/films".AsOsAgnostic() }
        });

        stats.GameCount.Should().Be(2);
        stats.ContentFileCount.Should().Be(2);
        stats.SizeOnDisk.Should().Be(300);
    }

    [Test]
    public void should_filter_by_multiple_tags()
    {
        var tag1 = GivenTag("4k");
        var tag2 = GivenTag("kids");

        var game1 = GivenGame(tags: new HashSet<int> { tag1.Id });
        var game2 = GivenGame(tags: new HashSet<int> { tag2.Id });
        GivenGame();

        GivenContentFile(game1.Id, 100);
        GivenContentFile(game2.Id, 200);

        var stats = Subject.GetLibraryStatistics(new StatisticsFilter
        {
            TagIds = new List<int> { tag1.Id, tag2.Id }
        });

        stats.GameCount.Should().Be(2);
        stats.ContentFileCount.Should().Be(2);
        stats.SizeOnDisk.Should().Be(300);
    }

    [Test]
    public void should_filter_by_multiple_quality_profiles()
    {
        var profile1 = GivenQualityProfile();
        var profile2 = GivenQualityProfile();
        var profile3 = GivenQualityProfile();

        GivenGame(qualityProfileId: profile1.Id);
        GivenGame(qualityProfileId: profile2.Id);
        GivenGame(qualityProfileId: profile3.Id);

        var stats = Subject.GetLibraryStatistics(new StatisticsFilter
        {
            QualityProfileIds = new List<int> { profile1.Id, profile3.Id }
        });

        stats.GameCount.Should().Be(2);
    }

    [Test]
    public void should_exclude_root_folders()
    {
        GivenGame(path: "/tv/Show 1".AsOsAgnostic());
        GivenGame(path: "/tv2/Show 2".AsOsAgnostic());
        GivenGame(path: "/films/Show 3".AsOsAgnostic());

        var stats = Subject.GetLibraryStatistics(new StatisticsFilter
        {
            RootFolderPaths = new List<string> { "/tv".AsOsAgnostic() },
            RootFolderPathsNot = true
        });

        stats.GameCount.Should().Be(2);
    }

    [Test]
    public void should_exclude_tags()
    {
        var tag1 = GivenTag("4k");
        var tag2 = GivenTag("kids");

        GivenGame(tags: new HashSet<int> { tag1.Id });
        GivenGame(tags: new HashSet<int> { tag2.Id });
        GivenGame();

        var stats = Subject.GetLibraryStatistics(new StatisticsFilter
        {
            TagIds = new List<int> { tag1.Id, tag2.Id },
            TagIdsNot = true
        });

        stats.GameCount.Should().Be(1);
    }

    [Test]
    public void should_exclude_quality_profiles()
    {
        var profile1 = GivenQualityProfile();
        var profile2 = GivenQualityProfile();

        GivenGame(qualityProfileId: profile1.Id);
        GivenGame(qualityProfileId: profile2.Id);

        var stats = Subject.GetLibraryStatistics(new StatisticsFilter
        {
            QualityProfileIds = new List<int> { profile1.Id },
            QualityProfileIdsNot = true
        });

        stats.GameCount.Should().Be(1);
    }

    [Test]
    public void should_combine_filters()
    {
        var tag = GivenTag("4k");

        var taggedMonitored = GivenGame(monitored: true, tags: new HashSet<int> { tag.Id });
        var taggedUnmonitored = GivenGame(monitored: false, tags: new HashSet<int> { tag.Id });
        GivenGame(monitored: true);

        GivenContentFile(taggedMonitored.Id, 100);
        GivenContentFile(taggedUnmonitored.Id, 200);

        var stats = Subject.GetLibraryStatistics(new StatisticsFilter { TagIds = new List<int> { tag.Id }, Monitored = true });

        stats.GameCount.Should().Be(1);
        stats.ContentFileCount.Should().Be(1);
        stats.SizeOnDisk.Should().Be(100);
    }

    [Test]
    public void should_count_content_files_per_quality()
    {
        var game = GivenGame();

        GivenContentFile(game.Id, 100, Quality.HDTV720p);
        GivenContentFile(game.Id, 200, Quality.HDTV720p);
        GivenContentFile(game.Id, 400, Quality.Bluray1080p);

        var stats = Subject.GetLibraryStatistics();

        stats.QualityStatistics.Should().HaveCount(2);

        var hdtvStats = stats.QualityStatistics[0];
        hdtvStats.Quality.Should().Be(Quality.HDTV720p);
        hdtvStats.ContentFileCount.Should().Be(2);
        hdtvStats.SizeOnDisk.Should().Be(300);

        var blurayStats = stats.QualityStatistics[1];
        blurayStats.Quality.Should().Be(Quality.Bluray1080p);
        blurayStats.ContentFileCount.Should().Be(1);
        blurayStats.SizeOnDisk.Should().Be(400);
    }
}
