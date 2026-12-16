using System;
using System.Linq;
using FizzWare.NBuilder;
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

        [SetUp]
        public void Setup()
        {
            _game = Builder<Game>.CreateNew()
                                     .With(v => v.Status = GameStatusType.Continuing)
                                     .Build();

            Mocker.GetMock<IContentService>()
                  .Setup(s => s.GetContentByGame(_game.Id))
                  .Returns(Builder<Content>.CreateListOfSize(2)
                                           .All()
                                           .With(e => e.ReleaseDate = DateTime.Today.AddDays(-100))
                                           .Build()
                                           .ToList());
        }

        private void GivenGameIsEnded()
        {
            _game.Status = GameStatusType.Ended;
        }

        private void GivenGameIsDeleted()
        {
            _game.Status = GameStatusType.Deleted;
        }

        private void GivenGameIsUpcoming()
        {
            _game.Status = GameStatusType.Upcoming;
        }

        private void GivenGameLastRefreshedMonthsAgo()
        {
            _game.LastInfoSync = DateTime.UtcNow.AddDays(-90);
        }

        private void GivenGameLastRefreshedYesterday()
        {
            _game.LastInfoSync = DateTime.UtcNow.AddDays(-1);
        }

        private void GivenGameLastRefreshedHalfADayAgo()
        {
            _game.LastInfoSync = DateTime.UtcNow.AddHours(-12);
        }

        private void GivenGameLastRefreshedRecently()
        {
            _game.LastInfoSync = DateTime.UtcNow.AddMinutes(-30);
        }

        private void GivenRecentlyAired()
        {
            Mocker.GetMock<IContentService>()
                              .Setup(s => s.GetContentByGame(_game.Id))
                              .Returns(Builder<Content>.CreateListOfSize(2)
                                                       .TheFirst(1)
                                                       .With(e => e.ReleaseDate = DateTime.Today.AddDays(-7))
                                                       .TheLast(1)
                                                       .With(e => e.ReleaseDate = DateTime.Today.AddDays(-100))
                                                       .Build()
                                                       .ToList());
        }

        [Test]
        public void should_return_true_if_running_game_last_refreshed_more_than_6_hours_ago()
        {
            GivenGameLastRefreshedHalfADayAgo();

            Subject.ShouldRefresh(_game).Should().BeTrue();
        }

        [Test]
        public void should_return_false_if_running_game_last_refreshed_less_than_6_hours_ago()
        {
            GivenGameLastRefreshedRecently();

            Subject.ShouldRefresh(_game).Should().BeFalse();
        }

        [Test]
        public void should_return_false_if_ended_game_last_refreshed_yesterday()
        {
            GivenGameIsEnded();
            GivenGameLastRefreshedYesterday();

            Subject.ShouldRefresh(_game).Should().BeFalse();
        }

        [Test]
        public void should_return_true_if_game_last_refreshed_more_than_30_days_ago()
        {
            GivenGameIsEnded();
            GivenGameLastRefreshedMonthsAgo();

            Subject.ShouldRefresh(_game).Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_content_released_in_last_30_days()
        {
            GivenGameIsEnded();
            GivenGameLastRefreshedYesterday();

            GivenRecentlyAired();

            Subject.ShouldRefresh(_game).Should().BeTrue();
        }

        [Test]
        public void should_return_false_when_recently_refreshed_ended_show_has_not_aired_for_30_days()
        {
            GivenGameIsEnded();
            GivenGameLastRefreshedYesterday();

            Subject.ShouldRefresh(_game).Should().BeFalse();
        }

        [Test]
        public void should_return_false_when_recently_refreshed_ended_show_aired_in_last_30_days()
        {
            GivenGameIsEnded();
            GivenGameLastRefreshedRecently();

            GivenRecentlyAired();

            Subject.ShouldRefresh(_game).Should().BeFalse();
        }

        [Test]
        public void should_return_true_if_deleted_game_last_refreshed_more_than_6_hours_ago()
        {
            GivenGameLastRefreshedHalfADayAgo();
            GivenGameIsDeleted();

            Subject.ShouldRefresh(_game).Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_upcoming_game_last_refreshed_more_than_6_hours_ago()
        {
            GivenGameLastRefreshedHalfADayAgo();
            GivenGameIsUpcoming();

            Subject.ShouldRefresh(_game).Should().BeTrue();
        }
    }
}
