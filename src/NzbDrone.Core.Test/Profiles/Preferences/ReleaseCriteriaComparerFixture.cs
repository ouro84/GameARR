using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Profiles.Preferences;

namespace NzbDrone.Core.Test.Profiles.Preferences
{
    // Criteria are written "languages|regions|formats|dump", for example "French,MULTI|Europe|ISO|verified"
    [TestFixture]
    public class ReleaseCriteriaComparerFixture
    {
        private PreferenceProfile _profile;

        [SetUp]
        public void Setup()
        {
            _profile = new PreferenceProfile
            {
                Languages = [Allowed(Language.French), Allowed(Language.English), Allowed(Language.Spanish), Unwanted(Language.Japanese)],
                Regions = [Allowed(Region.Europe), Allowed(Region.Usa), Unwanted(Region.Germany)],
                Formats = [Allowed("ISO"), Unwanted("IMG"), Allowed("CHD")],
                PreferVerifiedDump = true
            };
        }

        private static PreferenceItem<T> Allowed<T>(T value) => new() { Value = value, Allowed = true };
        private static PreferenceItem<T> Unwanted<T>(T value) => new() { Value = value, Allowed = false };

        private static ReleaseCriteria Read(string criteria)
        {
            var parts = criteria.Split('|').Select(p => p.Split(',', StringSplitOptions.RemoveEmptyEntries).ToList()).ToList();

            return new ReleaseCriteria
            {
                Languages = parts[0].Where(l => l != "MULTI").Select(name => Language.All.Single(l => l.Name == name)).ToList(),
                IsMultiLanguage = parts[0].Contains("MULTI"),
                Regions = parts[1].Select(Enum.Parse<Region>).ToList(),
                Formats = parts[2],
                IsVerifiedDump = parts[3].Any()
            };
        }

        // Language
        [TestCase("French|||", "MULTI|||")]
        [TestCase("MULTI|||", "English|||")]
        [TestCase("English|||", "Spanish|||")]
        [TestCase("Spanish|||", "|||")]
        [TestCase("|||", "Japanese|||")]
        [TestCase("MULTI|||", "|||")]
        [TestCase("English,French|||", "MULTI|||", Description = "the best allowed value counts")]
        [TestCase("English,MULTI|||", "English|||")]
        [TestCase("Japanese,English|||", "Spanish|||", Description = "an unwanted value beside an allowed one costs nothing")]

        // Region
        [TestCase("|Europe||", "|Usa||")]
        [TestCase("|Usa||", "|||")]
        [TestCase("|Usa||", "|Unknown||")]
        [TestCase("|||", "|Germany||")]
        [TestCase("|Germany,Europe||", "|Usa||")]

        // Format
        [TestCase("||ISO|", "||CHD|")]
        [TestCase("||CHD|", "|||")]
        [TestCase("|||", "||IMG|")]
        [TestCase("||CHD,ISO|", "||CHD|")]

        // Verified dump
        [TestCase("|||verified", "|||")]

        // The first criterion that differs decides
        [TestCase("French|||", "English|Europe|ISO|verified")]
        [TestCase("French|Europe||", "French|Usa|ISO|verified")]
        [TestCase("French|Europe|ISO|", "French|Europe|CHD|verified")]
        [TestCase("French|Europe|ISO|verified", "French|Europe|ISO|")]
        public void should_prefer_the_first(string better, string worse)
        {
            var comparer = new ReleaseCriteriaComparer(_profile);

            comparer.Compare(Read(better), Read(worse)).Should().BePositive();
            comparer.Compare(Read(worse), Read(better)).Should().BeNegative();
        }

        [TestCase("|||", "|||")]
        [TestCase("MULTI|Europe|ISO|", "MULTI|Europe|ISO|")]
        [TestCase("English,MULTI|||", "MULTI|||")]
        [TestCase("French,English|||", "French|||")]
        [TestCase("|Unknown||", "|||")]
        [TestCase("|Usa,Europe||", "|Europe||")]
        [TestCase("||CHD,IMG|", "||CHD|")]
        public void should_be_equal(string first, string second)
        {
            new ReleaseCriteriaComparer(_profile).Compare(Read(first), Read(second)).Should().Be(0);
        }

        [Test]
        public void should_ignore_the_verified_dump_when_it_is_not_preferred()
        {
            _profile.PreferVerifiedDump = false;

            new ReleaseCriteriaComparer(_profile).Compare(Read("|||verified"), Read("|||")).Should().Be(0);
        }

        [Test]
        public void should_rank_unknown_criteria_below_any_known_criteria()
        {
            var comparer = new ReleaseCriteriaComparer(_profile);

            comparer.Compare(Read("Japanese|Germany|IMG|"), null).Should().BePositive();
            comparer.Compare(null, Read("|||")).Should().BeNegative();
            comparer.Compare(null, null).Should().Be(0);
        }

        [TestCase("French|Europe|ISO|verified", true)]
        [TestCase("English,French|Usa,Europe|CHD,ISO|verified", true)]
        [TestCase("MULTI|Europe|ISO|verified", false)]
        [TestCase("French|Usa|ISO|verified", false)]
        [TestCase("French|Europe||verified", false)]
        [TestCase("French|Europe|ISO|", false)]
        [TestCase("|||", false)]
        public void should_tell_the_best_criteria(string criteria, bool expected)
        {
            new ReleaseCriteriaComparer(_profile).IsBest(Read(criteria)).Should().Be(expected);
        }

        [Test]
        public void should_not_take_unknown_criteria_for_the_best()
        {
            new ReleaseCriteriaComparer(_profile).IsBest(null).Should().BeFalse();
        }

        [Test]
        public void should_not_ask_for_a_format_on_a_platform_without_formats()
        {
            _profile.Formats = [];

            new ReleaseCriteriaComparer(_profile).IsBest(Read("French|Europe||verified")).Should().BeTrue();
        }

        [TestCase("French|||", true)]
        [TestCase("MULTI|||", true)]
        [TestCase("English,MULTI|||", true)]
        [TestCase("English,French|||", true)]
        [TestCase("French|Usa|CHD|", true, Description = "a better region, format or dump does not justify a replacement")]
        [TestCase("English|Europe|ISO|verified", false)]
        [TestCase("|Europe|ISO|verified", false)]
        [TestCase("Japanese|||", false)]
        [TestCase("French|Germany||", false, Description = "the profile refuses this region")]
        [TestCase("French||IMG|", false, Description = "the profile refuses this format")]
        [TestCase("|||", false)]
        public void should_tell_when_criteria_are_good_enough(string criteria, bool expected)
        {
            new ReleaseCriteriaComparer(_profile).MeetsCutoff(Read(criteria)).Should().Be(expected);
        }

        [Test]
        public void should_not_take_unknown_criteria_for_good_enough()
        {
            new ReleaseCriteriaComparer(_profile).MeetsCutoff(null).Should().BeFalse();
        }

        [TestCase("|||", "", "", "")]
        [TestCase("Japanese|||", "Japanese", "", "")]
        [TestCase("Japanese,German|||", "Japanese,German", "", "", Description = "German is missing from the profile")]
        [TestCase("Japanese,English|||", "", "", "")]
        [TestCase("Japanese,MULTI|||", "", "", "")]
        [TestCase("|Germany||", "", "Germany", "")]
        [TestCase("|Germany,Usa||", "", "", "")]
        [TestCase("|Unknown||", "", "", "")]
        [TestCase("|Unknown,Germany||", "", "Germany", "")]
        [TestCase("||IMG|", "", "", "IMG")]
        [TestCase("||IMG,CHD|", "", "", "")]
        public void should_list_the_unwanted_values(string criteria, string languages, string regions, string formats)
        {
            var comparer = new ReleaseCriteriaComparer(_profile);

            string.Join(",", comparer.GetUnwantedLanguages(Read(criteria))).Should().Be(languages);
            string.Join(",", comparer.GetUnwantedRegions(Read(criteria))).Should().Be(regions);
            string.Join(",", comparer.GetUnwantedFormats(Read(criteria))).Should().Be(formats);
        }

        [Test]
        public void should_sort_from_worst_to_best()
        {
            var criteria = new List<string> { "|||", "French|||", "MULTI|||", "Japanese|||", "English|||" };

            criteria.OrderBy(Read, new ReleaseCriteriaComparer(_profile))
                .Should().Equal("Japanese|||", "|||", "English|||", "MULTI|||", "French|||");
        }
    }
}
