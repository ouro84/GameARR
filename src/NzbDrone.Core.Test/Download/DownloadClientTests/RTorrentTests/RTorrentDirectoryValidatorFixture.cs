using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.Download.Clients.rTorrent;
using NzbDrone.Core.Download.Clients.RTorrent;
using NzbDrone.Core.RootFolders;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.Download.DownloadClientTests.RTorrentTests
{
    [TestFixture]
    public class RTorrentDirectoryValidatorFixture : CoreTest<RTorrentDirectoryValidator>
    {
        [SetUp]
        public void Setup()
        {
            Mocker.GetMock<IRootFolderService>().Setup(s => s.All()).Returns([]);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.FolderExists(It.IsAny<string>())).Returns(true);

            GivenPlatformFolders(@"D:\Jeux\snes".AsOsAgnostic(), @"E:\".AsOsAgnostic());
        }

        private string[] GetErrors(string directory, string host = "localhost")
        {
            return Subject.Validate(new RTorrentSettings { Host = host, Directory = directory?.AsOsAgnostic() })
                .Errors
                .Select(e => e.ErrorMessage)
                .ToArray();
        }

        [TestCase(@"D:\Jeux\snes", "the same as the folder of Platform 1")]
        [TestCase(@"D:\Jeux\snes\", "the same as the folder of Platform 1")]
        [TestCase(@"D:\Jeux\snes\downloads", "inside the folder of Platform 1")]
        [TestCase(@"D:\Jeux", "a parent of the folder of Platform 1")]
        [TestCase(@"E:\downloads", "inside the folder of Platform 2")]
        public void should_reject_a_directory_that_overlaps_a_platform_folder(string directory, string conflict)
        {
            GetErrors(directory).Should().ContainSingle().Which.Should().Contain(conflict);
            GetErrors(directory, "127.0.0.1").Should().ContainSingle().Which.Should().Contain(conflict);
        }

        [TestCase(@"D:\Jeux\downloads")]
        [TestCase(@"D:\Jeux\snes2")]
        [TestCase(@"D:\downloads")]
        [TestCase("")]
        [TestCase(null)]
        public void should_accept_another_directory(string directory)
        {
            GetErrors(directory).Should().BeEmpty();
        }

        // The path is the one of another machine
        [Test]
        public void should_not_check_the_directory_of_a_remote_client()
        {
            GetErrors(@"D:\Jeux\snes", "seedbox").Should().BeEmpty();
        }

        [Test]
        public void should_reject_a_directory_that_does_not_exist()
        {
            Mocker.GetMock<IDiskProvider>().Setup(s => s.FolderExists(It.IsAny<string>())).Returns(false);

            GetErrors(@"D:\downloads").Should().ContainSingle().Which.Should().Contain("does not exist");
        }
    }
}
