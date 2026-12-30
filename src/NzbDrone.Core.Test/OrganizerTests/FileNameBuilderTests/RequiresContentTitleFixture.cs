using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.OrganizerTests.FileNameBuilderTests
{
    [TestFixture]
    public class RequiresContentTitleFixture : CoreTest<FileNameBuilder>
    {
        private NamingConfig _namingConfig;

        [SetUp]
        public void Setup()
        {
            _namingConfig = NamingConfig.Default;
            _namingConfig.RenameContents = true;

            Mocker.GetMock<INamingConfigService>()
                  .Setup(c => c.GetConfig()).Returns(_namingConfig);
        }

        [Test]
        public void should_return_false_when_content_title_is_not_part_of_the_pattern()
        {
            _namingConfig.StandardContentFormat = "{Game Title} ({Game Year})";
            Subject.RequiresContentTitle().Should().BeFalse();
        }

        [Test]
        public void should_return_false_if_renaming_contents_is_off()
        {
            _namingConfig.RenameContents = false;
            _namingConfig.StandardContentFormat = "{Game Title} - {Content Title}";
            Subject.RequiresContentTitle().Should().BeFalse();
        }

        [Test]
        public void should_return_true_when_content_title_is_part_of_the_pattern()
        {
            _namingConfig.StandardContentFormat = "{Game Title} - {Content Title}";
            Subject.RequiresContentTitle().Should().BeTrue();
        }
    }
}
