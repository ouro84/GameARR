using System;
using System.Collections.Generic;
using FluentAssertions;
using Microsoft.AspNetCore.Http.HttpResults;
using NUnit.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;
using Sonarr.Api.V5.Calendar;

namespace NzbDrone.Api.Test.v5.Calendar;

[TestFixture]
public class CalendarFeedControllerFixture : TestBase<CalendarFeedController>
{
    [SetUp]
    public void Setup()
    {
        Mocker.GetMock<IContentService>()
            .Setup(s => s.ContentsBetweenDates(Moq.It.IsAny<DateTime>(), Moq.It.IsAny<DateTime>(), false))
            .Returns([new Content { Id = 7, GameId = 3, ReleaseDate = new DateTime(2017, 6, 30, 14, 0, 0, DateTimeKind.Utc) }]);

        Mocker.GetMock<IGameService>()
            .Setup(s => s.FindGames(Moq.It.IsAny<IEnumerable<int>>()))
            .Returns([new Game { Id = 3, Title = "Okami" }]);
    }

    // A game has no duration: the event is the moment of its release, not a time slot
    [TestCase(false, "DTSTART:20170630T140000Z")]
    [TestCase(true, "DTSTART;VALUE=DATE:20170630")]
    public void should_give_the_release_date_without_an_end(bool asAllDay, string expected)
    {
        var result = Subject.GetCalendarFeed(asAllDay: asAllDay).Result;

        result.Should().BeOfType<ContentHttpResult>()
            .Which.ResponseContent.Should().Contain(expected).And.NotContain("DTEND");
    }
}
