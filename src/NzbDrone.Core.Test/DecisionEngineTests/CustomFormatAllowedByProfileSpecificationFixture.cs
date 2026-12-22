using System;
using System.Collections.Generic;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.CustomFormats;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.DecisionEngineTests
{
    [TestFixture]

    public class CustomFormatAllowedByProfileSpecificationFixture : CoreTest<CustomFormatAllowedbyProfileSpecification>
    {
        private RemoteContent _remoteContent;

        private CustomFormat _format1;
        private CustomFormat _format2;

        [SetUp]
        public void Setup()
        {
            _format1 = new CustomFormat("Awesome Format");
            _format1.Id = 1;

            _format2 = new CustomFormat("Cool Format");
            _format2.Id = 2;

            var fakeSeries = Builder<Game>.CreateNew()
                .With(c => c.QualityProfile = new QualityProfile
                {
                    Cutoff = Quality.Bluray1080p.Id,
                    MinFormatScore = 1
                })
                .Build();

            _remoteContent = new RemoteContent
            {
                Game = fakeSeries,
                ParsedContentInfo = new ParsedContentInfo { Quality = new QualityModel(Quality.DVD, new Revision(version: 2)) },
            };

            CustomFormatsTestHelpers.GivenCustomFormats(_format1, _format2);
        }

        [Test]
        public void should_allow_if_format_score_greater_than_min()
        {
            _remoteContent.CustomFormats = new List<CustomFormat> { _format1 };
            _remoteContent.Game.QualityProfile.Value.FormatItems = CustomFormatsTestHelpers.GetSampleFormatItems(_format1.Name);
            _remoteContent.CustomFormatScore = _remoteContent.Game.QualityProfile.Value.CalculateCustomFormatScore(_remoteContent.CustomFormats);

            Subject.IsSatisfiedBy(_remoteContent, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_deny_if_format_score_not_greater_than_min()
        {
            _remoteContent.CustomFormats = new List<CustomFormat> { _format2 };
            _remoteContent.Game.QualityProfile.Value.FormatItems = CustomFormatsTestHelpers.GetSampleFormatItems(_format1.Name);
            _remoteContent.CustomFormatScore = _remoteContent.Game.QualityProfile.Value.CalculateCustomFormatScore(_remoteContent.CustomFormats);

            Console.WriteLine(_remoteContent.CustomFormatScore);
            Console.WriteLine(_remoteContent.Game.QualityProfile.Value.MinFormatScore);

            Subject.IsSatisfiedBy(_remoteContent, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_deny_if_format_score_not_greater_than_min_2()
        {
            _remoteContent.CustomFormats = new List<CustomFormat> { _format2, _format1 };
            _remoteContent.Game.QualityProfile.Value.FormatItems = CustomFormatsTestHelpers.GetSampleFormatItems(_format1.Name);
            _remoteContent.CustomFormatScore = _remoteContent.Game.QualityProfile.Value.CalculateCustomFormatScore(_remoteContent.CustomFormats);

            Subject.IsSatisfiedBy(_remoteContent, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_allow_if_all_format_is_defined_in_profile()
        {
            _remoteContent.CustomFormats = new List<CustomFormat> { _format2, _format1 };
            _remoteContent.Game.QualityProfile.Value.FormatItems = CustomFormatsTestHelpers.GetSampleFormatItems(_format1.Name, _format2.Name);
            _remoteContent.CustomFormatScore = _remoteContent.Game.QualityProfile.Value.CalculateCustomFormatScore(_remoteContent.CustomFormats);

            Subject.IsSatisfiedBy(_remoteContent, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_deny_if_no_format_was_parsed_and_min_score_positive()
        {
            _remoteContent.CustomFormats = new List<CustomFormat> { };
            _remoteContent.Game.QualityProfile.Value.FormatItems = CustomFormatsTestHelpers.GetSampleFormatItems(_format1.Name, _format2.Name);
            _remoteContent.CustomFormatScore = _remoteContent.Game.QualityProfile.Value.CalculateCustomFormatScore(_remoteContent.CustomFormats);

            Subject.IsSatisfiedBy(_remoteContent, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_allow_if_no_format_was_parsed_min_score_is_zero()
        {
            _remoteContent.CustomFormats = new List<CustomFormat> { };
            _remoteContent.Game.QualityProfile.Value.FormatItems = CustomFormatsTestHelpers.GetSampleFormatItems(_format1.Name, _format2.Name);
            _remoteContent.Game.QualityProfile.Value.MinFormatScore = 0;
            _remoteContent.CustomFormatScore = _remoteContent.Game.QualityProfile.Value.CalculateCustomFormatScore(_remoteContent.CustomFormats);

            Subject.IsSatisfiedBy(_remoteContent, new()).Accepted.Should().BeTrue();
        }
    }
}
