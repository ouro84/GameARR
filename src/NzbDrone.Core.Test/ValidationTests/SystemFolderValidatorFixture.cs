using System;
using System.IO;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Common.EnvironmentInfo;
using NzbDrone.Core.Platforms;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Validation.Paths;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.ValidationTests
{
    public class SystemFolderValidatorFixture : CoreTest<SystemFolderValidator>
    {
        private TestValidator<Platform> _validator;

        [SetUp]
        public void Setup()
        {
            _validator = new TestValidator<Platform>
                            {
                                v => v.RuleFor(s => s.Path).SetValidator(Subject)
                            };
        }

        [Test]
        public void should_not_be_valid_if_set_to_windows_folder()
        {
            WindowsOnly();

            var platform = new Platform { Path = Environment.GetFolderPath(Environment.SpecialFolder.Windows) };

            _validator.Validate(platform).IsValid.Should().BeFalse();
        }

        [Test]
        public void should_not_be_valid_if_child_of_windows_folder()
        {
            WindowsOnly();

            var platform = new Platform { Path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Test") };

            _validator.Validate(platform).IsValid.Should().BeFalse();
        }

        [Test]
        public void should_not_be_valid_if_set_to_bin_folder()
        {
            PosixOnly();

            var bin = OsInfo.IsOsx ? "/System" : "/bin";
            var platform = new Platform { Path = bin };

            _validator.Validate(platform).IsValid.Should().BeFalse();
        }

        [Test]
        public void should_not_be_valid_if_child_of_bin_folder()
        {
            PosixOnly();

            var bin = OsInfo.IsOsx ? "/System" : "/bin";
            var platform = new Platform { Path = Path.Combine(bin, "test") };

            _validator.Validate(platform).IsValid.Should().BeFalse();
        }
    }
}
