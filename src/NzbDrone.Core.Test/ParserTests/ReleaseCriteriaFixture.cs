using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ParserTests
{
    [TestFixture]
    public class ReleaseCriteriaFixture : CoreTest
    {
        private static void AssertContradicts(ReleaseCriteria first, ReleaseCriteria second, bool expected)
        {
            first.Contradicts(second).Should().Be(expected);
            second.Contradicts(first).Should().Be(expected);
        }

        [Test]
        public void should_list_every_criterion_in_the_summary()
        {
            var criteria = new ReleaseCriteria
            {
                Languages = [Language.French],
                IsMultiLanguage = true,
                Regions = [Region.Europe, Region.Usa],
                Formats = ["ISO"],
                IsVerifiedDump = true
            };

            criteria.GetSummary().Should().Be("French, MULTI, Europe, USA, ISO, Verified dump");
            criteria.ToString().Should().Be(criteria.GetSummary());
        }

        [Test]
        public void should_have_an_empty_summary_when_the_name_says_nothing()
        {
            new ReleaseCriteria().GetSummary().Should().BeEmpty();
            new ReleaseCriteria().ToString().Should().Be("No criteria");
        }

        [Test]
        public void should_contradict_when_no_region_is_shared()
        {
            AssertContradicts(new ReleaseCriteria { Regions = [Region.Europe] }, new ReleaseCriteria { Regions = [Region.Usa] }, true);
            AssertContradicts(new ReleaseCriteria { Regions = [Region.Europe] }, new ReleaseCriteria { Regions = [Region.Usa, Region.Europe] }, false);
        }

        [Test]
        public void should_contradict_when_no_language_is_shared()
        {
            AssertContradicts(new ReleaseCriteria { Languages = [Language.French] }, new ReleaseCriteria { Languages = [Language.German] }, true);
            AssertContradicts(new ReleaseCriteria { Languages = [Language.French] }, new ReleaseCriteria { IsMultiLanguage = true, Languages = [Language.German] }, false);
        }

        [Test]
        public void should_not_contradict_what_a_name_leaves_out()
        {
            var criteria = new ReleaseCriteria { Languages = [Language.French], Regions = [Region.Europe], Formats = ["ISO"] };

            criteria.Contradicts(null).Should().BeFalse();
            AssertContradicts(criteria, new ReleaseCriteria(), false);
            AssertContradicts(criteria, new ReleaseCriteria { Regions = [Region.Unknown] }, false);
            AssertContradicts(criteria, new ReleaseCriteria { Formats = ["CHD"] }, false);
        }
    }
}
