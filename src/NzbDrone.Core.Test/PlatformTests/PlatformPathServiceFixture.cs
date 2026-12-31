using System;
using System.IO;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Platforms;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.PlatformTests
{
    [TestFixture]
    public class PlatformPathServiceFixture : CoreTest
    {
        private readonly string _folder = @"D:\Jeux\snes".AsOsAgnostic();

        private IPlatformPathService Subject => Mocker.Resolve<IPlatformPathService>();

        [SetUp]
        public void Setup()
        {
            GivenPlatformFolders(_folder, @"E:\".AsOsAgnostic());
        }

        private void GivenEmptyFolder(params ContentFile[] files)
        {
            Mocker.GetMock<IDiskProvider>().Setup(s => s.FolderEmpty(_folder)).Returns(true);
            Mocker.GetMock<IMediaFileRepository>().Setup(s => s.GetFilesByPlatform(1)).Returns([.. files]);
        }

        [TestCase(1, "Zelda (1991).sfc", @"D:\Jeux\snes\Zelda (1991).sfc")]
        [TestCase(1, "Hades (2020)", @"D:\Jeux\snes\Hades (2020)")]
        [TestCase(1, "..Hades..iso", @"D:\Jeux\snes\..Hades..iso")]
        [TestCase(2, "Hades.iso", @"E:\Hades.iso")]
        public void should_give_the_path_of_an_element(int platformId, string relativePath, string expected)
        {
            var file = new ContentFile { PlatformId = platformId, RelativePath = relativePath };

            Subject.GetPath(file).Should().Be(expected.AsOsAgnostic());
            Subject.TryGetPath(file, out var path).Should().BeTrue();
            path.Should().Be(expected.AsOsAgnostic());
            Subject.GetRelativePath(platformId, expected.AsOsAgnostic()).Should().Be(relativePath);
        }

        // Both separators are refused on every system: the library may go from one to the other
        [TestCase(null)]
        [TestCase("")]
        [TestCase(" ")]
        [TestCase(".")]
        [TestCase("..")]
        [TestCase("...")]
        [TestCase(". ")]
        [TestCase(@"..\x")]
        [TestCase("../x")]
        [TestCase(@"PC\Hades")]
        [TestCase("PC/Hades")]
        [TestCase(@"PC\")]
        [TestCase(@"\x")]
        [TestCase("/x")]
        [TestCase(@"D:\Jeux\Celeste")]
        public void should_refuse_what_is_not_the_name_of_an_element(string relativePath)
        {
            foreach (var platformId in new[] { 1, 2 })
            {
                var file = new ContentFile { PlatformId = platformId, RelativePath = relativePath };

                Assert.Throws<PlatformFolderException>(() => Subject.GetPath(file));
                Subject.TryGetPath(file, out _).Should().BeFalse();
            }
        }

        [Test]
        public void should_refuse_a_path_on_the_current_folder_of_a_drive()
        {
            WindowsOnly();

            Assert.Throws<PlatformFolderException>(() => Subject.GetPath(1, "D:x"));
        }

        // The result would be relative to the working folder of the application
        [Test]
        public void should_refuse_an_element_without_folder()
        {
            GivenPlatformFolders("");

            foreach (var platformId in new[] { 1, 3 })
            {
                Assert.Throws<PlatformFolderException>(() => Subject.GetPath(platformId, "Hades.iso"));
                Subject.TryGetPath(new ContentFile { PlatformId = platformId, RelativePath = "Hades.iso" }, out _).Should().BeFalse();
                Subject.GetState(platformId).Should().Be(PlatformFolderState.NotSet);
            }
        }

        [TestCase(@"D:\Jeux\snes")]
        [TestCase(@"D:\Jeux")]
        [TestCase(@"D:\Jeux\snes2\Hades")]
        [TestCase(@"D:\Jeux\snes\PC\Hades")]
        public void should_refuse_a_path_that_is_not_directly_in_the_folder(string path)
        {
            Assert.Throws<PlatformFolderException>(() => Subject.GetRelativePath(1, path.AsOsAgnostic()));
        }

        [TestCase(@"D:\Jeux\snes\Hades", 1)]
        [TestCase(@"D:\Jeux\snes\PC\Hades", 1)]
        [TestCase(@"E:\Hades", 2)]
        [TestCase(@"D:\Jeux\snes", null)]
        [TestCase(@"D:\Jeux\snes2\Hades", null)]
        public void should_find_the_platform_of_a_path(string path, int? platformId)
        {
            Subject.FindByElementPath(path.AsOsAgnostic())?.PlatformId.Should().Be(platformId.GetValueOrDefault());
            (Subject.FindByElementPath(path.AsOsAgnostic()) != null).Should().Be(platformId.HasValue);
        }

        [Test]
        public void should_use_a_folder_that_holds_something()
        {
            Mocker.GetMock<IMediaFileRepository>().Setup(s => s.GetFilesByPlatform(1)).Returns([new ContentFile()]);

            Subject.GetState(1).Should().Be(PlatformFolderState.Usable);
            Subject.FindUnusableReason(1).Should().BeNull();
            Assert.DoesNotThrow(() => Subject.EnsureUsable(1));
        }

        [Test]
        public void should_use_an_empty_folder_before_the_first_import()
        {
            GivenEmptyFolder();

            Subject.GetState(1).Should().Be(PlatformFolderState.Usable);
        }

        [Test]
        public void should_not_use_an_empty_folder_that_should_hold_games()
        {
            GivenEmptyFolder(new ContentFile());

            Subject.GetState(1).Should().Be(PlatformFolderState.Unplugged);
            Subject.FindUnusableReason(1).Should().Contain(_folder);
            Assert.Throws<PlatformFolderException>(() => Subject.EnsureUsable(1));
        }

        [Test]
        public void should_not_use_a_missing_folder()
        {
            Mocker.GetMock<IDiskProvider>().Setup(s => s.FolderExists(_folder)).Returns(false);

            Subject.GetState(1).Should().Be(PlatformFolderState.Missing);
            Subject.FindUnusableReason(1).Should().Contain(_folder);
            Assert.Throws<PlatformFolderException>(() => Subject.EnsureUsable(1));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void should_not_use_a_folder_that_cannot_be_read(bool isDenied)
        {
            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FolderEmpty(_folder))
                  .Throws(isDenied ? new UnauthorizedAccessException() : new IOException());

            Subject.GetState(1).Should().Be(PlatformFolderState.Missing);
            ExceptionVerification.ExpectedWarns(1);
        }
    }
}
