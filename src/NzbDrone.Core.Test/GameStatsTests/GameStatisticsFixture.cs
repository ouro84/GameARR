using System;
using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.GameStats;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.GameStatsTests
{
    [TestFixture]
    public class GameStatisticsFixture : DbTest<GameStatisticsRepository, Game>
    {
        private Game _game;
        private Content _content;
        private EpisodeFile _contentFile;

        [SetUp]
        public void Setup()
        {
            _game = Builder<Game>.CreateNew()
                                        .With(s => s.Runtime = 30)
                                        .BuildNew();

            _game.Id = Db.Insert(_game).Id;

            _content = Builder<Content>.CreateNew()
                                          .With(e => e.EpisodeFileId = 0)
                                          .With(e => e.Monitored = false)
                                          .With(e => e.GameId = _game.Id)
                                          .With(e => e.ReleaseDate = DateTime.Today.AddDays(5))
                                          .BuildNew();

            _contentFile = Builder<EpisodeFile>.CreateNew()
                                           .With(e => e.SeriesId = _game.Id)
                                           .With(e => e.Quality = new QualityModel(Quality.HDTV720p))
                                           .With(e => e.Languages = new List<Language> { Language.English })
                                           .BuildNew();
        }

        private void GivenContentWithFile()
        {
            _content.EpisodeFileId = 1;
        }

        private void GivenOldContent()
        {
            _content.ReleaseDate = DateTime.Now.AddSeconds(-10);
        }

        private void GivenMonitoredContent()
        {
            _content.Monitored = true;
        }

        private void GivenContent()
        {
            Db.Insert(_content);
        }

        private void GivenContentFile()
        {
            Db.Insert(_contentFile);
        }

        [Test]
        public void should_get_stats_for_game()
        {
            GivenMonitoredContent();
            GivenContent();

            var stats = Subject.GameStatistics();

            stats.Should().HaveCount(1);
            stats.First().NextAiring.Should().BeCloseTo(_content.ReleaseDate.Value, TimeSpan.FromMilliseconds(1000));
            stats.First().PreviousAiring.Should().NotHaveValue();
        }

        [Test]
        public void should_not_have_next_airing_for_content_with_file()
        {
            GivenContentWithFile();
            GivenContent();

            var stats = Subject.GameStatistics();

            stats.Should().HaveCount(1);
            stats.First().NextAiring.Should().NotHaveValue();
        }

        [Test]
        public void should_have_previous_airing_for_old_content_without_file_monitored()
        {
            GivenMonitoredContent();
            GivenOldContent();
            GivenContent();

            var stats = Subject.GameStatistics();

            stats.Should().HaveCount(1);
            stats.First().NextAiring.Should().NotHaveValue();
            stats.First().PreviousAiring.Should().BeCloseTo(_content.ReleaseDate.Value, TimeSpan.FromMilliseconds(1000));
        }

        [Test]
        public void should_not_have_previous_airing_for_old_content_without_file_unmonitored()
        {
            GivenOldContent();
            GivenContent();

            var stats = Subject.GameStatistics();

            stats.Should().HaveCount(1);
            stats.First().NextAiring.Should().NotHaveValue();
            stats.First().PreviousAiring.Should().NotHaveValue();
        }

        [Test]
        public void should_not_include_unmonitored_content_in_content_count()
        {
            GivenContent();

            var stats = Subject.GameStatistics();

            stats.Should().HaveCount(1);
            stats.First().ContentCount.Should().Be(0);
        }

        [Test]
        public void should_include_unmonitored_content_with_file_in_content_count()
        {
            GivenContentWithFile();
            GivenContent();

            var stats = Subject.GameStatistics();

            stats.Should().HaveCount(1);
            stats.First().ContentCount.Should().Be(1);
        }

        [Test]
        public void should_have_size_on_disk_of_zero_when_no_content_file()
        {
            GivenContent();

            var stats = Subject.GameStatistics();

            stats.Should().HaveCount(1);
            stats.First().SizeOnDisk.Should().Be(0);
        }

        [Test]
        public void should_have_size_on_disk_when_content_file_exists()
        {
            GivenContentWithFile();
            GivenContent();
            GivenContentFile();

            var stats = Subject.GameStatistics();

            stats.Should().HaveCount(1);
            stats.First().SizeOnDisk.Should().Be(_contentFile.Size);
        }

        [Test]
        public void should_not_duplicate_size_for_multi_content_files()
        {
            GivenContentWithFile();
            GivenContent();
            GivenContentFile();

            var content2 = _content.JsonClone();

            content2.Id = 0;
            content2.ContentNumber += 1;

            Db.Insert(content2);

            var stats = Subject.GameStatistics();

            stats.Should().HaveCount(1);
            stats.First().SizeOnDisk.Should().Be(_contentFile.Size);
        }

        [Test]
        public void should_read_every_column_of_a_port()
        {
            GivenContentWithFile();
            GivenMonitoredContent();
            GivenOldContent();
            _content.PlatformId = 3;
            GivenContent();

            _contentFile.SeasonNumber = 3;
            _contentFile.Size = 100;
            _contentFile.ReleaseGroup = "GROUP";
            _contentFile.ReleaseType = ReleaseType.SeasonPack;
            GivenContentFile();

            var stats = Subject.GameStatistics().Single();

            stats.GameId.Should().Be(_game.Id);
            stats.PlatformId.Should().Be(3);
            stats.TotalContentCount.Should().Be(1);
            stats.MonitoredContentCount.Should().Be(1);
            stats.ContentCount.Should().Be(1);
            stats.ContentFileCount.Should().Be(1);
            stats.LastAired.Should().BeCloseTo(_content.ReleaseDate.Value, TimeSpan.FromMilliseconds(1000));
            stats.SizeOnDisk.Should().Be(100);
            stats.ReleaseGroups.Should().Equal("GROUP");
            stats.ReleaseTypes.Should().Equal(ReleaseType.SeasonPack);
            stats.ContentFileQualities.Should().Equal(Quality.HDTV720p);
        }
    }
}
