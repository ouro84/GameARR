using System;
using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MetadataSource.SkyHook;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.TvTests
{
    [TestFixture]
    public class RefreshContentServiceFixture : CoreTest<RefreshContentService>
    {
        private List<Content> _insertedEpisodes;
        private List<Content> _updatedEpisodes;
        private List<Content> _deletedEpisodes;
        private Tuple<Game, List<Content>> _gameOfThrones;

        [OneTimeSetUp]
        public void TestFixture()
        {
            UseRealHttp();

            _gameOfThrones = Mocker.Resolve<SkyHookProxy>().GetSeriesInfo(121361, Language.English, SeasonType.Official); // Game of thrones

            // Remove specials.
            _gameOfThrones.Item2.RemoveAll(v => v.PlatformId == 0);
        }

        private List<Content> GetEpisodes()
        {
            return _gameOfThrones.Item2.JsonClone();
        }

        private Game GetSeries()
        {
            var series = _gameOfThrones.Item1.JsonClone();

            return series;
        }

        private Game GetAnimeSeries()
        {
            var series = Builder<Game>.CreateNew().Build();
            series.SeriesType = SeriesTypes.Anime;

            return series;
        }

        [SetUp]
        public void Setup()
        {
            _insertedEpisodes = new List<Content>();
            _updatedEpisodes = new List<Content>();
            _deletedEpisodes = new List<Content>();

            Mocker.GetMock<IContentService>().Setup(c => c.InsertMany(It.IsAny<List<Content>>()))
                .Callback<List<Content>>(e => _insertedEpisodes = e);

            Mocker.GetMock<IContentService>().Setup(c => c.UpdateMany(It.IsAny<List<Content>>()))
                .Callback<List<Content>>(e => _updatedEpisodes = e);

            Mocker.GetMock<IContentService>().Setup(c => c.DeleteMany(It.IsAny<List<Content>>()))
                .Callback<List<Content>>(e => _deletedEpisodes = e);
        }

        [Test]
        public void should_create_all_when_no_existing_episodes()
        {
            Mocker.GetMock<IContentService>().Setup(c => c.GetContentByGame(It.IsAny<int>()))
                .Returns(new List<Content>());

            Subject.RefreshContentInfo(GetSeries(), GetEpisodes());

            _insertedEpisodes.Should().HaveSameCount(GetEpisodes());
            _updatedEpisodes.Should().BeEmpty();
            _deletedEpisodes.Should().BeEmpty();

            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_update_all_when_all_existing_episodes()
        {
            Mocker.GetMock<IContentService>().Setup(c => c.GetContentByGame(It.IsAny<int>()))
                .Returns(GetEpisodes());

            Subject.RefreshContentInfo(GetSeries(), GetEpisodes());

            _insertedEpisodes.Should().BeEmpty();
            _updatedEpisodes.Should().HaveSameCount(GetEpisodes());
            _deletedEpisodes.Should().BeEmpty();
        }

        [Test]
        public void should_delete_all_when_all_existing_episodes_are_gone_from_datasource()
        {
            Mocker.GetMock<IContentService>().Setup(c => c.GetContentByGame(It.IsAny<int>()))
                .Returns(GetEpisodes());

            Subject.RefreshContentInfo(GetSeries(), new List<Content>());

            _insertedEpisodes.Should().BeEmpty();
            _updatedEpisodes.Should().BeEmpty();
            _deletedEpisodes.Should().HaveSameCount(GetEpisodes());
        }

        [Test]
        public void should_delete_duplicated_episodes_based_on_season_episode_number()
        {
            var duplicateEpisodes = GetEpisodes().Skip(5).Take(2).ToList();

            Mocker.GetMock<IContentService>().Setup(c => c.GetContentByGame(It.IsAny<int>()))
                .Returns(GetEpisodes().Union(duplicateEpisodes).ToList());

            Subject.RefreshContentInfo(GetSeries(), GetEpisodes());

            _insertedEpisodes.Should().BeEmpty();
            _updatedEpisodes.Should().HaveSameCount(GetEpisodes());
            _deletedEpisodes.Should().HaveSameCount(duplicateEpisodes);
        }

        [Test]
        public void should_not_change_monitored_status_for_existing_episodes()
        {
            var series = GetSeries();
            series.Ports = new List<Port>();
            series.Ports.Add(new Port { PlatformId = 1, Monitored = false });

            var episodes = GetEpisodes();

            episodes.ForEach(e => e.Monitored = true);

            Mocker.GetMock<IContentService>().Setup(c => c.GetContentByGame(It.IsAny<int>()))
                .Returns(episodes);

            Subject.RefreshContentInfo(series, GetEpisodes());

            _updatedEpisodes.Should().HaveSameCount(GetEpisodes());
            _updatedEpisodes.Should().OnlyContain(e => e.Monitored == true);
        }

        [Test]
        public void should_not_set_monitored_status_for_old_episodes_to_false_if_episodes_existed()
        {
            var series = GetSeries();
            series.Ports = new List<Port>();
            series.Ports.Add(new Port { PlatformId = 1, Monitored = true });

            var episodes = GetEpisodes().OrderBy(v => v.PlatformId).ThenBy(v => v.ContentNumber).Take(5).ToList();

            episodes[1].ReleaseDate = DateTime.UtcNow.AddDays(-15);
            episodes[2].ReleaseDate = DateTime.UtcNow.AddDays(-10);
            episodes[3].ReleaseDate = DateTime.UtcNow.AddDays(1);

            var existingEpisodes = episodes.Skip(4).ToList();

            Mocker.GetMock<IContentService>().Setup(c => c.GetContentByGame(It.IsAny<int>()))
                .Returns(existingEpisodes);

            Subject.RefreshContentInfo(series, episodes);

            _insertedEpisodes = _insertedEpisodes.OrderBy(v => v.ContentNumber).ToList();

            _insertedEpisodes.Should().HaveCount(4);
            _insertedEpisodes[0].Monitored.Should().Be(true);
            _insertedEpisodes[1].Monitored.Should().Be(true);
            _insertedEpisodes[2].Monitored.Should().Be(true);
            _insertedEpisodes[3].Monitored.Should().Be(true);

            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_remove_duplicate_remote_episodes_before_processing()
        {
            Mocker.GetMock<IContentService>().Setup(c => c.GetContentByGame(It.IsAny<int>()))
                .Returns(new List<Content>());

            var episodes = Builder<Content>.CreateListOfSize(5)
                                           .TheFirst(2)
                                           .With(e => e.PlatformId = 1)
                                           .With(e => e.ContentNumber = 1)
                                           .Build()
                                           .ToList();

            Subject.RefreshContentInfo(GetSeries(), episodes);

            _insertedEpisodes.Should().HaveCount(episodes.Count - 1);
            _updatedEpisodes.Should().BeEmpty();
            _deletedEpisodes.Should().BeEmpty();
        }

        [Test]
        public void should_set_absolute_episode_number_for_anime()
        {
            var episodes = Builder<Content>.CreateListOfSize(3).Build().ToList();

            Mocker.GetMock<IContentService>().Setup(c => c.GetContentByGame(It.IsAny<int>()))
                .Returns(new List<Content>());

            Subject.RefreshContentInfo(GetAnimeSeries(), episodes);

            _insertedEpisodes.All(e => e.AbsoluteEpisodeNumber.HasValue).Should().BeTrue();
            _updatedEpisodes.Should().BeEmpty();
            _deletedEpisodes.Should().BeEmpty();
        }

        [Test]
        public void should_set_absolute_episode_number_even_if_not_previously_set_for_anime()
        {
            var episodes = Builder<Content>.CreateListOfSize(3).Build().ToList();

            var existingEpisodes = episodes.JsonClone();
            existingEpisodes.ForEach(e => e.AbsoluteEpisodeNumber = null);

            Mocker.GetMock<IContentService>().Setup(c => c.GetContentByGame(It.IsAny<int>()))
                .Returns(existingEpisodes);

            Subject.RefreshContentInfo(GetAnimeSeries(), episodes);

            _insertedEpisodes.Should().BeEmpty();
            _updatedEpisodes.All(e => e.AbsoluteEpisodeNumber.HasValue).Should().BeTrue();
            _deletedEpisodes.Should().BeEmpty();
        }

        [Test]
        public void should_ignore_episodes_with_no_absolute_episode_in_distinct_by_absolute()
        {
            var episodes = Builder<Content>.CreateListOfSize(10)
                                           .Build()
                                           .ToList();

            episodes[0].AbsoluteEpisodeNumber = null;
            episodes[1].AbsoluteEpisodeNumber = null;
            episodes[2].AbsoluteEpisodeNumber = null;
            episodes[3].AbsoluteEpisodeNumber = null;
            episodes[4].AbsoluteEpisodeNumber = null;

            Mocker.GetMock<IContentService>().Setup(c => c.GetContentByGame(It.IsAny<int>()))
                .Returns(new List<Content>());

            Subject.RefreshContentInfo(GetAnimeSeries(), episodes);

            _insertedEpisodes.Should().HaveCount(episodes.Count);
        }

        [Test]
        public void should_override_empty_airdate_for_direct_to_dvd()
        {
            var series = GetSeries();
            series.Status = SeriesStatusType.Ended;

            var episodes = Builder<Content>.CreateListOfSize(10)
                                           .All()
                                           .With(v => v.ReleaseDate = null)
                                           .BuildListOfNew();

            Mocker.GetMock<IContentService>().Setup(c => c.GetContentByGame(It.IsAny<int>()))
                .Returns(new List<Content>());

            List<Content> updateEpisodes = null;
            Mocker.GetMock<IContentService>().Setup(c => c.InsertMany(It.IsAny<List<Content>>()))
                .Callback<List<Content>>(c => updateEpisodes = c);

            Subject.RefreshContentInfo(series, episodes);

            updateEpisodes.Should().NotBeNull();
            updateEpisodes.Should().NotBeEmpty();
            updateEpisodes.All(v => v.ReleaseDate.HasValue).Should().BeTrue();
        }

        [Test]
        public void should_use_tba_for_episode_title_when_null()
        {
            Mocker.GetMock<IContentService>().Setup(c => c.GetContentByGame(It.IsAny<int>()))
                .Returns(new List<Content>());

            var episodes = Builder<Content>.CreateListOfSize(1)
                                           .All()
                                           .With(e => e.Title = null)
                                           .Build()
                                           .ToList();

            Subject.RefreshContentInfo(GetSeries(), episodes);

            _insertedEpisodes.First().Title.Should().Be("TBA");
        }

        [Test]
        public void should_update_air_date_when_multiple_episodes_air_on_the_same_day()
        {
            Mocker.GetMock<IContentService>().Setup(c => c.GetContentByGame(It.IsAny<int>()))
                .Returns(new List<Content>());

            var now = DateTime.UtcNow;
            var series = GetSeries();

            var episodes = Builder<Content>.CreateListOfSize(2)
                                           .All()
                                           .With(e => e.PlatformId = 1)
                                           .With(e => e.AirDate = now.ToShortDateString())
                                           .With(e => e.ReleaseDate = now)
                                           .Build()
                                           .ToList();

            Subject.RefreshContentInfo(series, episodes);

            _insertedEpisodes.First().ReleaseDate.Value.ToString("s").Should().Be(episodes.First().ReleaseDate.Value.ToString("s"));
            _insertedEpisodes.Last().ReleaseDate.Value.ToString("s").Should().Be(episodes.First().ReleaseDate.Value.AddMinutes(series.Runtime).ToString("s"));
        }

        [Test]
        public void should_not_update_air_date_when_more_than_three_episodes_air_on_the_same_day()
        {
            Mocker.GetMock<IContentService>().Setup(c => c.GetContentByGame(It.IsAny<int>()))
                .Returns(new List<Content>());

            var now = DateTime.UtcNow;
            var series = GetSeries();

            var episodes = Builder<Content>.CreateListOfSize(4)
                                           .All()
                                           .With(e => e.PlatformId = 1)
                                           .With(e => e.AirDate = now.ToShortDateString())
                                           .With(e => e.ReleaseDate = now)
                                           .Build()
                                           .ToList();

            Subject.RefreshContentInfo(series, episodes);

            _insertedEpisodes.Should().OnlyContain(e => e.ReleaseDate.Value.ToString("s") == episodes.First().ReleaseDate.Value.ToString("s"));
        }

        [Test]
        public void should_match_anime_episodes_by_season_and_episode_numbers()
        {
            var episodes = Builder<Content>.CreateListOfSize(2)
                .Build()
                .ToList();

            episodes[0].AbsoluteEpisodeNumber = null;
            episodes[0].PlatformId.Should().NotBe(episodes[1].PlatformId);
            episodes[0].ContentNumber.Should().NotBe(episodes[1].ContentNumber);

            var existingEpisode = new Content
            {
                PlatformId = episodes[0].PlatformId,
                ContentNumber = episodes[0].ContentNumber,
                AbsoluteEpisodeNumber = episodes[1].AbsoluteEpisodeNumber
            };

            Mocker.GetMock<IContentService>().Setup(c => c.GetContentByGame(It.IsAny<int>()))
                .Returns(new List<Content> { existingEpisode });

            Subject.RefreshContentInfo(GetAnimeSeries(), episodes);

            _updatedEpisodes.First().PlatformId.Should().Be(episodes[0].PlatformId);
            _updatedEpisodes.First().ContentNumber.Should().Be(episodes[0].ContentNumber);
            _updatedEpisodes.First().AbsoluteEpisodeNumber.Should().Be(episodes[0].AbsoluteEpisodeNumber);

            _insertedEpisodes.First().PlatformId.Should().Be(episodes[1].PlatformId);
            _insertedEpisodes.First().ContentNumber.Should().Be(episodes[1].ContentNumber);
            _insertedEpisodes.First().AbsoluteEpisodeNumber.Should().Be(episodes[1].AbsoluteEpisodeNumber);
        }

        [Test]
        public void should_mark_updated_episodes_that_have_newly_added_absolute_episode_number()
        {
            var episodes = Builder<Content>.CreateListOfSize(3)
                .Build()
                .ToList();

            var existingEpisodes = new List<Content>
            {
                episodes[0],
                episodes[1]
            };

            existingEpisodes[0].AbsoluteEpisodeNumber = null;

            Mocker.GetMock<IContentService>().Setup(c => c.GetContentByGame(It.IsAny<int>()))
                .Returns(existingEpisodes);

            Subject.RefreshContentInfo(GetAnimeSeries(), episodes);

            _updatedEpisodes.First().PlatformId.Should().Be(episodes[1].PlatformId);
            _updatedEpisodes.First().ContentNumber.Should().Be(episodes[1].ContentNumber);
            _updatedEpisodes.First().AbsoluteEpisodeNumber.Should().NotBeNull();
            _updatedEpisodes.First().AbsoluteEpisodeNumberAdded.Should().BeTrue();

            _insertedEpisodes.Any(e => e.AbsoluteEpisodeNumberAdded).Should().BeFalse();
        }

        [Test]
        public void should_monitor_new_episode_if_season_is_monitored()
        {
            var series = GetSeries();
            series.Ports = new List<Port>();
            series.Ports.Add(new Port { PlatformId = 1, Monitored = true });

            var episodes = Builder<Content>.CreateListOfSize(2)
                .All()
                .With(e => e.PlatformId = 1)
                .Build()
                .ToList();

            var existingEpisode = new Content
            {
                PlatformId = episodes[0].PlatformId,
                ContentNumber = episodes[0].ContentNumber,
                Monitored = true
            };

            Mocker.GetMock<IContentService>().Setup(c => c.GetContentByGame(It.IsAny<int>()))
                .Returns(new List<Content> { existingEpisode });

            Subject.RefreshContentInfo(series, episodes);

            _updatedEpisodes.Should().HaveCount(1);
            _insertedEpisodes.Should().HaveCount(1);
            _insertedEpisodes.Should().OnlyContain(e => e.Monitored == true);
        }

        [Test]
        public void should_not_monitor_new_episode_if_season_is_not_monitored()
        {
            var series = GetSeries();
            series.Ports = new List<Port>();
            series.Ports.Add(new Port { PlatformId = 1, Monitored = false });

            var episodes = Builder<Content>.CreateListOfSize(2)
                .All()
                .With(e => e.PlatformId = 1)
                .Build()
                .ToList();

            var existingEpisode = new Content
            {
                PlatformId = episodes[0].PlatformId,
                ContentNumber = episodes[0].ContentNumber,
                Monitored = true
            };

            Mocker.GetMock<IContentService>().Setup(c => c.GetContentByGame(It.IsAny<int>()))
                .Returns(new List<Content> { existingEpisode });

            Subject.RefreshContentInfo(series, episodes);

            _updatedEpisodes.Should().HaveCount(1);
            _insertedEpisodes.Should().HaveCount(1);
            _insertedEpisodes.Should().OnlyContain(e => e.Monitored == false);
        }
    }
}
