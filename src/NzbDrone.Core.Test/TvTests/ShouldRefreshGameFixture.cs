using System;
using System.Collections.Generic;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.TvTests
{
    [TestFixture]
    public class ShouldRefreshGameFixture : TestBase<ShouldRefreshGame>
    {
        private Game _game;
        private List<Content> _contents;

        [SetUp]
        public void Setup()
        {
            _game = new Game { Id = 1, Title = "Game", Status = GameStatusType.Released };
            _contents = new List<Content>();

            Mocker.GetMock<IContentService>()
                  .Setup(s => s.GetContentByGame(_game.Id))
                  .Returns(_contents);
        }

        private void GivenLastRefresh(double daysAgo)
        {
            _game.LastInfoSync = DateTime.UtcNow.AddDays(-daysAgo);
        }

        private void GivenBaseGame(int platformId, double releasedDaysAgo)
        {
            GivenContent(platformId, 1, releasedDaysAgo);
        }

        private void GivenContent(int platformId, int contentNumber, double releasedDaysAgo)
        {
            _contents.Add(new Content
            {
                GameId = _game.Id,
                PlatformId = platformId,
                ContentNumber = contentNumber,
                Title = "Content",
                ReleaseDate = DateTime.UtcNow.AddDays(-releasedDaysAgo)
            });
        }

        [TestCase(GameStatusType.Upcoming)]
        [TestCase(GameStatusType.Released)]
        [TestCase(GameStatusType.Cancelled)]
        [TestCase(GameStatusType.Deleted)]
        public void should_not_refresh_twice_in_six_hours(GameStatusType status)
        {
            _game.Status = status;
            GivenBaseGame(1, 5);
            GivenLastRefresh(5.9 / 24);

            Subject.ShouldRefresh(_game).Should().BeFalse();
        }

        [TestCase(0.5, false)]
        [TestCase(1, true)]
        public void should_refresh_an_upcoming_game_every_day(double daysAgo, bool expected)
        {
            _game.Status = GameStatusType.Upcoming;
            GivenLastRefresh(daysAgo);

            Subject.ShouldRefresh(_game).Should().Be(expected);
        }

        [TestCase(0.5, false)]
        [TestCase(1, true)]
        public void should_refresh_a_game_released_in_the_last_30_days_every_day(double daysAgo, bool expected)
        {
            GivenBaseGame(1, 29);
            GivenLastRefresh(daysAgo);

            Subject.ShouldRefresh(_game).Should().Be(expected);
        }

        [TestCase(GameStatusType.Released)]
        [TestCase(GameStatusType.Cancelled)]
        [TestCase(GameStatusType.Deleted)]
        public void should_refresh_an_older_game_every_14_days(GameStatusType status)
        {
            _game.Status = status;
            GivenBaseGame(1, 31);

            GivenLastRefresh(13.9);
            Subject.ShouldRefresh(_game).Should().BeFalse();

            GivenLastRefresh(14);
            Subject.ShouldRefresh(_game).Should().BeTrue();
        }

        [Test]
        public void should_date_a_game_from_its_first_release()
        {
            // A late port and a new DLC do not make the game a recent one
            GivenBaseGame(1, 1000);
            GivenBaseGame(2, 5);
            GivenContent(1, 2, 5);
            GivenLastRefresh(2);

            Subject.ShouldRefresh(_game).Should().BeFalse();
        }

        [Test]
        public void should_refresh_a_released_game_without_a_date_every_14_days()
        {
            GivenLastRefresh(2);
            Subject.ShouldRefresh(_game).Should().BeFalse();

            GivenLastRefresh(14);
            Subject.ShouldRefresh(_game).Should().BeTrue();
        }

        [Test]
        public void should_refresh_a_game_that_never_was()
        {
            _game.LastInfoSync = null;

            Subject.ShouldRefresh(_game).Should().BeTrue();
        }
    }
}
