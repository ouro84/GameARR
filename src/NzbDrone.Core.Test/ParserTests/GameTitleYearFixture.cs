using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ParserTests
{
    [TestFixture]
    public class GameTitleYearFixture : CoreTest
    {
        [TestCase("Hades (2020)", "Hades", 2020)]
        [TestCase("Hades [2020]", "Hades", 2020)]
        [TestCase("Doom 2016", "Doom", 2016)]
        [TestCase("Hades", "Hades", null)]
        [TestCase("1942", "1942", null)]
        [TestCase("Cyberpunk 2077", "Cyberpunk", 2077)]
        [TestCase("Anno 1800", "Anno 1800", null)]
        public void should_split_the_title_and_the_year(string name, string title, int? year)
        {
            GameTitleYear.Split(name).Should().Be((title, year));
        }
    }
}
