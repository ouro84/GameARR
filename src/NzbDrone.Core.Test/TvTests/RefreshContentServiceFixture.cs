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
        private List<Content> _insertedContents;
        private List<Content> _updatedContents;
        private List<Content> _deletedContents;
        private Tuple<Game, List<Content>> _gameOfThrones;

        [OneTimeSetUp]
        public void TestFixture()
        {
            UseRealHttp();

            _gameOfThrones = Mocker.Resolve<SkyHookProxy>().GetSeriesInfo(121361, Language.English, SeasonType.Official); // Game of thrones

            // Remove specials.
            _gameOfThrones.Item2.RemoveAll(v => v.PlatformId == 0);
        }

        private List<Content> GetContents()
        {
            return _gameOfThrones.Item2.JsonClone();
        }

        private Game GetGame()
        {
            var game = _gameOfThrones.Item1.JsonClone();

            return game;
        }

        private Game GetAnimeSeries()
        {
            var game = Builder<Game>.CreateNew().Build();
            game.SeriesType = SeriesTypes.Anime;

            return game;
        }

        [SetUp]
        public void Setup()
        {
            _insertedContents = new List<Content>();
            _updatedContents = new List<Content>();
            _deletedContents = new List<Content>();

            Mocker.GetMock<IContentService>().Setup(c => c.InsertMany(It.IsAny<List<Content>>()))
                .Callback<List<Content>>(e => _insertedContents = e);

            Mocker.GetMock<IContentService>().Setup(c => c.UpdateMany(It.IsAny<List<Content>>()))
                .Callback<List<Content>>(e => _updatedContents = e);

            Mocker.GetMock<IContentService>().Setup(c => c.DeleteMany(It.IsAny<List<Content>>()))
                .Callback<List<Content>>(e => _deletedContents = e);
        }

        [Test]
        public void should_create_all_when_no_existing_contents()
        {
            Mocker.GetMock<IContentService>().Setup(c => c.GetContentByGame(It.IsAny<int>()))
                .Returns(new List<Content>());

            Subject.RefreshContentInfo(GetGame(), GetContents());

            _insertedContents.Should().HaveSameCount(GetContents());
            _updatedContents.Should().BeEmpty();
            _deletedContents.Should().BeEmpty();

            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_update_all_when_all_existing_contents()
        {
            Mocker.GetMock<IContentService>().Setup(c => c.GetContentByGame(It.IsAny<int>()))
                .Returns(GetContents());

            Subject.RefreshContentInfo(GetGame(), GetContents());

            _insertedContents.Should().BeEmpty();
            _updatedContents.Should().HaveSameCount(GetContents());
            _deletedContents.Should().BeEmpty();
        }

        [Test]
        public void should_delete_all_when_all_existing_contents_are_gone_from_datasource()
        {
            Mocker.GetMock<IContentService>().Setup(c => c.GetContentByGame(It.IsAny<int>()))
                .Returns(GetContents());

            Subject.RefreshContentInfo(GetGame(), new List<Content>());

            _insertedContents.Should().BeEmpty();
            _updatedContents.Should().BeEmpty();
            _deletedContents.Should().HaveSameCount(GetContents());
        }

        [Test]
        public void should_delete_duplicated_contents_based_on_port_content_number()
        {
            var duplicateContents = GetContents().Skip(5).Take(2).ToList();

            Mocker.GetMock<IContentService>().Setup(c => c.GetContentByGame(It.IsAny<int>()))
                .Returns(GetContents().Union(duplicateContents).ToList());

            Subject.RefreshContentInfo(GetGame(), GetContents());

            _insertedContents.Should().BeEmpty();
            _updatedContents.Should().HaveSameCount(GetContents());
            _deletedContents.Should().HaveSameCount(duplicateContents);
        }

        [Test]
        public void should_not_change_monitored_status_for_existing_contents()
        {
            var game = GetGame();
            game.Ports = new List<Port>();
            game.Ports.Add(new Port { PlatformId = 1, Monitored = false });

            var contents = GetContents();

            contents.ForEach(e => e.Monitored = true);

            Mocker.GetMock<IContentService>().Setup(c => c.GetContentByGame(It.IsAny<int>()))
                .Returns(contents);

            Subject.RefreshContentInfo(game, GetContents());

            _updatedContents.Should().HaveSameCount(GetContents());
            _updatedContents.Should().OnlyContain(e => e.Monitored == true);
        }

        [Test]
        public void should_not_set_monitored_status_for_old_contents_to_false_if_contents_existed()
        {
            var game = GetGame();
            game.Ports = new List<Port>();
            game.Ports.Add(new Port { PlatformId = 1, Monitored = true });

            var contents = GetContents().OrderBy(v => v.PlatformId).ThenBy(v => v.ContentNumber).Take(5).ToList();

            contents[1].ReleaseDate = DateTime.UtcNow.AddDays(-15);
            contents[2].ReleaseDate = DateTime.UtcNow.AddDays(-10);
            contents[3].ReleaseDate = DateTime.UtcNow.AddDays(1);

            var existingContents = contents.Skip(4).ToList();

            Mocker.GetMock<IContentService>().Setup(c => c.GetContentByGame(It.IsAny<int>()))
                .Returns(existingContents);

            Subject.RefreshContentInfo(game, contents);

            _insertedContents = _insertedContents.OrderBy(v => v.ContentNumber).ToList();

            _insertedContents.Should().HaveCount(4);
            _insertedContents[0].Monitored.Should().Be(true);
            _insertedContents[1].Monitored.Should().Be(true);
            _insertedContents[2].Monitored.Should().Be(true);
            _insertedContents[3].Monitored.Should().Be(true);

            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_remove_duplicate_remote_contents_before_processing()
        {
            Mocker.GetMock<IContentService>().Setup(c => c.GetContentByGame(It.IsAny<int>()))
                .Returns(new List<Content>());

            var contents = Builder<Content>.CreateListOfSize(5)
                                           .TheFirst(2)
                                           .With(e => e.PlatformId = 1)
                                           .With(e => e.ContentNumber = 1)
                                           .Build()
                                           .ToList();

            Subject.RefreshContentInfo(GetGame(), contents);

            _insertedContents.Should().HaveCount(contents.Count - 1);
            _updatedContents.Should().BeEmpty();
            _deletedContents.Should().BeEmpty();
        }

        [Test]
        public void should_set_absolute_episode_number_for_anime()
        {
            var contents = Builder<Content>.CreateListOfSize(3).Build().ToList();

            Mocker.GetMock<IContentService>().Setup(c => c.GetContentByGame(It.IsAny<int>()))
                .Returns(new List<Content>());

            Subject.RefreshContentInfo(GetAnimeSeries(), contents);

            _insertedContents.All(e => e.AbsoluteEpisodeNumber.HasValue).Should().BeTrue();
            _updatedContents.Should().BeEmpty();
            _deletedContents.Should().BeEmpty();
        }

        [Test]
        public void should_set_absolute_episode_number_even_if_not_previously_set_for_anime()
        {
            var contents = Builder<Content>.CreateListOfSize(3).Build().ToList();

            var existingContents = contents.JsonClone();
            existingContents.ForEach(e => e.AbsoluteEpisodeNumber = null);

            Mocker.GetMock<IContentService>().Setup(c => c.GetContentByGame(It.IsAny<int>()))
                .Returns(existingContents);

            Subject.RefreshContentInfo(GetAnimeSeries(), contents);

            _insertedContents.Should().BeEmpty();
            _updatedContents.All(e => e.AbsoluteEpisodeNumber.HasValue).Should().BeTrue();
            _deletedContents.Should().BeEmpty();
        }

        [Test]
        public void should_ignore_episodes_with_no_absolute_episode_in_distinct_by_absolute()
        {
            var contents = Builder<Content>.CreateListOfSize(10)
                                           .Build()
                                           .ToList();

            contents[0].AbsoluteEpisodeNumber = null;
            contents[1].AbsoluteEpisodeNumber = null;
            contents[2].AbsoluteEpisodeNumber = null;
            contents[3].AbsoluteEpisodeNumber = null;
            contents[4].AbsoluteEpisodeNumber = null;

            Mocker.GetMock<IContentService>().Setup(c => c.GetContentByGame(It.IsAny<int>()))
                .Returns(new List<Content>());

            Subject.RefreshContentInfo(GetAnimeSeries(), contents);

            _insertedContents.Should().HaveCount(contents.Count);
        }

        [Test]
        public void should_override_empty_airdate_for_direct_to_dvd()
        {
            var game = GetGame();
            game.Status = GameStatusType.Ended;

            var contents = Builder<Content>.CreateListOfSize(10)
                                           .All()
                                           .With(v => v.ReleaseDate = null)
                                           .BuildListOfNew();

            Mocker.GetMock<IContentService>().Setup(c => c.GetContentByGame(It.IsAny<int>()))
                .Returns(new List<Content>());

            List<Content> updateContents = null;
            Mocker.GetMock<IContentService>().Setup(c => c.InsertMany(It.IsAny<List<Content>>()))
                .Callback<List<Content>>(c => updateContents = c);

            Subject.RefreshContentInfo(game, contents);

            updateContents.Should().NotBeNull();
            updateContents.Should().NotBeEmpty();
            updateContents.All(v => v.ReleaseDate.HasValue).Should().BeTrue();
        }

        [Test]
        public void should_use_tba_for_content_title_when_null()
        {
            Mocker.GetMock<IContentService>().Setup(c => c.GetContentByGame(It.IsAny<int>()))
                .Returns(new List<Content>());

            var contents = Builder<Content>.CreateListOfSize(1)
                                           .All()
                                           .With(e => e.Title = null)
                                           .Build()
                                           .ToList();

            Subject.RefreshContentInfo(GetGame(), contents);

            _insertedContents.First().Title.Should().Be("TBA");
        }

        [Test]
        public void should_update_air_date_when_multiple_episodes_air_on_the_same_day()
        {
            Mocker.GetMock<IContentService>().Setup(c => c.GetContentByGame(It.IsAny<int>()))
                .Returns(new List<Content>());

            var now = DateTime.UtcNow;
            var game = GetGame();

            var contents = Builder<Content>.CreateListOfSize(2)
                                           .All()
                                           .With(e => e.PlatformId = 1)
                                           .With(e => e.AirDate = now.ToShortDateString())
                                           .With(e => e.ReleaseDate = now)
                                           .Build()
                                           .ToList();

            Subject.RefreshContentInfo(game, contents);

            _insertedContents.First().ReleaseDate.Value.ToString("s").Should().Be(contents.First().ReleaseDate.Value.ToString("s"));
            _insertedContents.Last().ReleaseDate.Value.ToString("s").Should().Be(contents.First().ReleaseDate.Value.AddMinutes(game.Runtime).ToString("s"));
        }

        [Test]
        public void should_not_update_air_date_when_more_than_three_episodes_air_on_the_same_day()
        {
            Mocker.GetMock<IContentService>().Setup(c => c.GetContentByGame(It.IsAny<int>()))
                .Returns(new List<Content>());

            var now = DateTime.UtcNow;
            var game = GetGame();

            var contents = Builder<Content>.CreateListOfSize(4)
                                           .All()
                                           .With(e => e.PlatformId = 1)
                                           .With(e => e.AirDate = now.ToShortDateString())
                                           .With(e => e.ReleaseDate = now)
                                           .Build()
                                           .ToList();

            Subject.RefreshContentInfo(game, contents);

            _insertedContents.Should().OnlyContain(e => e.ReleaseDate.Value.ToString("s") == contents.First().ReleaseDate.Value.ToString("s"));
        }

        [Test]
        public void should_match_anime_episodes_by_season_and_episode_numbers()
        {
            var contents = Builder<Content>.CreateListOfSize(2)
                .Build()
                .ToList();

            contents[0].AbsoluteEpisodeNumber = null;
            contents[0].PlatformId.Should().NotBe(contents[1].PlatformId);
            contents[0].ContentNumber.Should().NotBe(contents[1].ContentNumber);

            var existingContent = new Content
            {
                PlatformId = contents[0].PlatformId,
                ContentNumber = contents[0].ContentNumber,
                AbsoluteEpisodeNumber = contents[1].AbsoluteEpisodeNumber
            };

            Mocker.GetMock<IContentService>().Setup(c => c.GetContentByGame(It.IsAny<int>()))
                .Returns(new List<Content> { existingContent });

            Subject.RefreshContentInfo(GetAnimeSeries(), contents);

            _updatedContents.First().PlatformId.Should().Be(contents[0].PlatformId);
            _updatedContents.First().ContentNumber.Should().Be(contents[0].ContentNumber);
            _updatedContents.First().AbsoluteEpisodeNumber.Should().Be(contents[0].AbsoluteEpisodeNumber);

            _insertedContents.First().PlatformId.Should().Be(contents[1].PlatformId);
            _insertedContents.First().ContentNumber.Should().Be(contents[1].ContentNumber);
            _insertedContents.First().AbsoluteEpisodeNumber.Should().Be(contents[1].AbsoluteEpisodeNumber);
        }

        [Test]
        public void should_mark_updated_episodes_that_have_newly_added_absolute_episode_number()
        {
            var contents = Builder<Content>.CreateListOfSize(3)
                .Build()
                .ToList();

            var existingContents = new List<Content>
            {
                contents[0],
                contents[1]
            };

            existingContents[0].AbsoluteEpisodeNumber = null;

            Mocker.GetMock<IContentService>().Setup(c => c.GetContentByGame(It.IsAny<int>()))
                .Returns(existingContents);

            Subject.RefreshContentInfo(GetAnimeSeries(), contents);

            _updatedContents.First().PlatformId.Should().Be(contents[1].PlatformId);
            _updatedContents.First().ContentNumber.Should().Be(contents[1].ContentNumber);
            _updatedContents.First().AbsoluteEpisodeNumber.Should().NotBeNull();
            _updatedContents.First().AbsoluteEpisodeNumberAdded.Should().BeTrue();

            _insertedContents.Any(e => e.AbsoluteEpisodeNumberAdded).Should().BeFalse();
        }

        [Test]
        public void should_monitor_new_content_if_port_is_monitored()
        {
            var game = GetGame();
            game.Ports = new List<Port>();
            game.Ports.Add(new Port { PlatformId = 1, Monitored = true });

            var contents = Builder<Content>.CreateListOfSize(2)
                .All()
                .With(e => e.PlatformId = 1)
                .Build()
                .ToList();

            var existingContent = new Content
            {
                PlatformId = contents[0].PlatformId,
                ContentNumber = contents[0].ContentNumber,
                Monitored = true
            };

            Mocker.GetMock<IContentService>().Setup(c => c.GetContentByGame(It.IsAny<int>()))
                .Returns(new List<Content> { existingContent });

            Subject.RefreshContentInfo(game, contents);

            _updatedContents.Should().HaveCount(1);
            _insertedContents.Should().HaveCount(1);
            _insertedContents.Should().OnlyContain(e => e.Monitored == true);
        }

        [Test]
        public void should_not_monitor_new_content_if_port_is_not_monitored()
        {
            var game = GetGame();
            game.Ports = new List<Port>();
            game.Ports.Add(new Port { PlatformId = 1, Monitored = false });

            var contents = Builder<Content>.CreateListOfSize(2)
                .All()
                .With(e => e.PlatformId = 1)
                .Build()
                .ToList();

            var existingContent = new Content
            {
                PlatformId = contents[0].PlatformId,
                ContentNumber = contents[0].ContentNumber,
                Monitored = true
            };

            Mocker.GetMock<IContentService>().Setup(c => c.GetContentByGame(It.IsAny<int>()))
                .Returns(new List<Content> { existingContent });

            Subject.RefreshContentInfo(game, contents);

            _updatedContents.Should().HaveCount(1);
            _insertedContents.Should().HaveCount(1);
            _insertedContents.Should().OnlyContain(e => e.Monitored == false);
        }
    }
}
