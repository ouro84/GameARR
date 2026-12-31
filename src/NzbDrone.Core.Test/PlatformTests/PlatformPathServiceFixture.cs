using System;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Platforms;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.PlatformTests
{
    [TestFixture]
    public class PlatformPathServiceFixture : CoreTest<PlatformPathService>
    {
        private string GetPath(string folder, string relativePath)
        {
            return Subject.GetPath(new Game { Path = folder?.AsOsAgnostic() }, new ContentFile { RelativePath = relativePath?.AsOsAgnostic() });
        }

        [TestCase(@"D:\Jeux\Hades", "Hades.iso", @"D:\Jeux\Hades\Hades.iso")]
        [TestCase(@"D:\Jeux\Hades", @"PC\Hades (2020)", @"D:\Jeux\Hades\PC\Hades (2020)")]
        [TestCase(@"D:\Jeux\Hades", "..Hades..iso", @"D:\Jeux\Hades\..Hades..iso")]
        [TestCase(@"E:\", "Hades.iso", @"E:\Hades.iso")]
        public void should_give_the_path_of_an_element(string folder, string relativePath, string expected)
        {
            GetPath(folder, relativePath).Should().Be(expected.AsOsAgnostic());
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase(" ")]
        [TestCase(".")]
        [TestCase("..")]
        [TestCase(@"..\x")]
        [TestCase(@"PC\..\..\x")]
        [TestCase(@"PC\.")]
        [TestCase(@"PC\")]
        [TestCase(@"\x")]
        [TestCase(@"D:\Jeux\Celeste")]
        public void should_refuse_a_relative_path_that_names_no_element_of_the_folder(string relativePath)
        {
            Assert.Throws<InvalidOperationException>(() => GetPath(@"D:\Jeux\Hades", relativePath));
            Assert.Throws<InvalidOperationException>(() => GetPath(@"E:\", relativePath));
        }

        [Test]
        public void should_refuse_a_path_on_the_current_folder_of_a_drive()
        {
            WindowsOnly();

            Assert.Throws<InvalidOperationException>(() => GetPath(@"D:\Jeux\Hades", "D:x"));
        }

        // The result would be relative to the working folder of the application
        [TestCase(null)]
        [TestCase("")]
        public void should_refuse_an_element_without_folder(string folder)
        {
            Assert.Throws<InvalidOperationException>(() => GetPath(folder, "Hades.iso"));
        }
    }
}
