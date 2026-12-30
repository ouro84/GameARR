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
            _validator.RuleFor(c => c.GameFolderFormat).ValidGameFolderFormat();
            _validator.RuleFor(c => c.PortFolderFormat).ValidPortFolderFormat();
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
        public void should_reject_a_content_format_that_does_not_name_the_game(string format)
        {
            var config = NamingConfig.Default;
            config.StandardContentFormat = format;

            var result = _validator.Validate(config);

            result.IsValid.Should().BeFalse();
            result.Errors.Select(e => e.PropertyName).Distinct().Should().Equal(nameof(NamingConfig.StandardContentFormat));
        }

        [TestCase("{Platform}", true)]
        [TestCase("{Game Title} {platform:10}", true)]
        [TestCase("{Game Title}", false)]
        [TestCase("{Unknown}", false)]
        public void should_require_the_platform_in_the_port_folder(string format, bool valid)
        {
            var config = NamingConfig.Default;
            config.PortFolderFormat = format;

            _validator.Validate(config).IsValid.Should().Be(valid);
        }

        [TestCase("{Game Title}", true)]
        [TestCase("{Unknown Title}", false)]
        [TestCase("{Original Title}", false)]
        public void should_require_the_game_title_in_the_game_folder(string format, bool valid)
        {
            var config = NamingConfig.Default;
            config.GameFolderFormat = format;

            _validator.Validate(config).IsValid.Should().Be(valid);
        }
    }
}
