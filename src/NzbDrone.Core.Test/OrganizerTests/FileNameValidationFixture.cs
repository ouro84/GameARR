using System.Linq;
using FluentAssertions;
using FluentValidation;
using NUnit.Framework;
using NzbDrone.Core.Organizer;

namespace NzbDrone.Core.Test.OrganizerTests
{
    [TestFixture]
    public class FileNameValidationFixture
    {
        private InlineValidator<NamingConfig> _validator;

        [SetUp]
        public void Setup()
        {
            _validator = new InlineValidator<NamingConfig>();
            _validator.RuleFor(c => c.StandardContentFormat).ValidContentFormat();
        }

        [Test]
        public void should_accept_the_default_formats()
        {
            _validator.Validate(NamingConfig.Default).IsValid.Should().BeTrue();
        }

        [TestCase("{Game Title}")]
        [TestCase("{Game.CleanTitle}")]
        [TestCase("{Game TitleYear}")]
        [TestCase("{Game TitleTheWithoutYear}")]
        [TestCase("{Game Title:30} {[Platform]}")]
        [TestCase("{Original Title}")]
        [TestCase("{Original Filename}")]
        public void should_accept_a_content_format_that_names_the_game(string format)
        {
            var config = NamingConfig.Default;
            config.StandardContentFormat = format;

            _validator.Validate(config).IsValid.Should().BeTrue();
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("{Content Title}")]
        [TestCase("{Game Year}")]
        [TestCase("{Platform}")]
        [TestCase("{Unknown Title}")]
        [TestCase("{Platform}\\{Game Title}")]
        [TestCase("{Platform}/{Game Title}")]
        [TestCase("{Game Title}/")]
        public void should_reject_a_content_format_that_does_not_name_the_game_or_holds_a_folder(string format)
        {
            var config = NamingConfig.Default;
            config.StandardContentFormat = format;

            var result = _validator.Validate(config);

            result.IsValid.Should().BeFalse();
            result.Errors.Select(e => e.PropertyName).Distinct().Should().Equal(nameof(NamingConfig.StandardContentFormat));
        }
    }
}
