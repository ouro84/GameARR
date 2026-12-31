using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Test.Common;
using Sonarr.Api.V5.Parse;

namespace NzbDrone.Api.Test.v5.Parse;

[TestFixture]
public class ParseControllerFixture : TestBase<ParseController>
{
    [SetUp]
    public void Setup()
    {
        Mocker.GetMock<IParsingService>()
              .Setup(s => s.Map(It.IsAny<ParsedContentInfo>(), (SearchCriteriaBase)null))
              .Returns<ParsedContentInfo, SearchCriteriaBase>((parsed, _) => new RemoteContent { ParsedContentInfo = parsed });
    }

    [TestCase("[PS2] Resident Evil 4 [EU-MULTI] ISO", "PS2")]
    [TestCase("Supraland-PLAZA", null)]
    public void should_name_the_platform_of_the_release(string title, string expected)
    {
        Subject.Parse(title, null).Value.PlatformName.Should().Be(expected);
    }

    [Test]
    public void should_show_the_criteria_of_the_release()
    {
        var criteria = Subject.Parse("[PS2] Resident Evil 4 [EU-MULTI] ISO", null).Value.ParsedContentInfo.Criteria;

        criteria.IsMultiLanguage.Should().BeTrue();
        criteria.Regions.Should().Equal(Region.Europe);
        criteria.Formats.Should().Equal("ISO");
    }
}
