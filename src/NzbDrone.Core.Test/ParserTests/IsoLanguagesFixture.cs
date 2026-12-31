using System.Globalization;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ParserTests
{
    [TestFixture]
    public class IsoLanguagesFixture : CoreTest
    {
        [TestCase("ITALIAN", "Italian")]
        [TestCase("INDONESIAN", "Indonesian")]
        public void should_find_iso_language_regardless_of_culture(string name, string languageName)
        {
            var current = CultureInfo.CurrentCulture;
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("tr-TR");

            try
            {
                var result = IsoLanguages.FindByName(name);
                result.Should().NotBeNull();
                result.Language.Should().Be(Language.All.Single(l => l.Name == languageName));
            }
            finally
            {
                CultureInfo.CurrentCulture = current;
            }
        }
    }
}
