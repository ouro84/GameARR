using System;
using System.Collections.Generic;
using System.IO;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Common.EnvironmentInfo;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Platforms;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.PlatformTests
{
    [TestFixture]
    public class PlatformFolderServiceFixture : CoreTest<PlatformFolderService>
    {
        [SetUp]
        public void Setup()
        {
            GivenPlatformFolders(@"D:\Jeux\snes".AsOsAgnostic(), @"E:\".AsOsAgnostic());

            Mocker.GetMock<IGameService>()
                  .Setup(s => s.GetAllGamePaths())
                  .Returns(new Dictionary<int, string> { { 1, @"D:\Bibliothèque\Hades".AsOsAgnostic() } });

            Mocker.GetMock<IConfigService>().SetupGet(s => s.RecycleBin).Returns(@"D:\Corbeille".AsOsAgnostic());
            Mocker.GetMock<IAppFolderInfo>().SetupGet(s => s.AppDataFolder).Returns(@"D:\Données\GameARR".AsOsAgnostic());
            Mocker.GetMock<IAppFolderInfo>().SetupGet(s => s.StartUpFolder).Returns(@"D:\Programmes\GameARR\bin".AsOsAgnostic());
        }

        [TestCase(@"D:\Jeux\snes", "the same as")]
        [TestCase(@"D:\Jeux\snes\", "the same as")]
        [TestCase(@"D:\Jeux\snes\bin", "inside")]
        [TestCase(@"D:\Jeux\snes\a\b", "inside")]
        [TestCase(@"D:\Jeux", "a parent of")]
        [TestCase(@"D:\", "a parent of")]
        [TestCase(@"E:\", "the same as")]
        [TestCase(@"E:\bin", "inside")]
        public void should_find_an_overlap(string path, string relationship)
        {
            var overlap = Subject.FindOverlap(path.AsOsAgnostic());

            overlap.Should().NotBeNull();
            overlap.Relationship.Should().Be(relationship);
        }

        [TestCase(@"D:\Jeux\snes2")]
        [TestCase(@"D:\Jeux\sne")]
        [TestCase(@"D:\Jeux2")]
        [TestCase(@"D:\Jeux\nes")]
        [TestCase(@"F:\")]
        public void should_not_find_an_overlap_with_another_folder(string path)
        {
            Subject.FindOverlap(path.AsOsAgnostic()).Should().BeNull();
            Subject.FindHeldBy(path.AsOsAgnostic()).Should().BeNull();
        }

        [TestCase("")]
        [TestCase(null)]
        public void should_not_find_an_overlap_without_path(string path)
        {
            Subject.FindOverlap(path).Should().BeNull();
            Subject.FindHeldBy(path).Should().BeNull();
        }

        [Test]
        public void should_ignore_the_case_on_windows()
        {
            WindowsOnly();

            Subject.FindOverlap(@"d:\JEUX\SNES\bin").Should().NotBeNull();
        }

        [TestCase(@"D:\Jeux\snes")]
        [TestCase(@"D:\Jeux")]
        [TestCase(@"D:\")]
        [TestCase(@"E:\")]
        public void should_find_the_platform_folder_that_a_path_holds(string path)
        {
            Subject.FindHeldBy(path.AsOsAgnostic()).Should().NotBeNull();
        }

        [TestCase(@"D:\Jeux\snes\Chrono Trigger (1995).sfc")]
        [TestCase(@"E:\Hades (2020)")]
        public void should_not_take_an_element_for_the_platform_folder_that_holds_it(string path)
        {
            Subject.FindHeldBy(path.AsOsAgnostic()).Should().BeNull();
        }

        [TestCase(@"D:\Jeux\snes", "the folder of Platform 1")]
        [TestCase(@"D:\Jeux\snes\nes", "the folder of Platform 1")]
        [TestCase(@"D:\Jeux", "the folder of Platform 1")]
        [TestCase(@"E:\nes", "the folder of Platform 2")]
        [TestCase(@"D:\Corbeille", "the recycling bin")]
        [TestCase(@"D:\Corbeille\nes", "the recycling bin")]
        [TestCase(@"D:\Données", "the data folder of the application")]
        [TestCase(@"D:\Données\GameARR", "the data folder of the application")]
        [TestCase(@"D:\Données\GameARR\nes", "the data folder of the application")]
        [TestCase(@"D:\Programmes", "the folder of the application")]
        [TestCase(@"D:\Programmes\GameARR\bin", "the folder of the application")]
        [TestCase(@"D:\Programmes\GameARR\bin\nes", "the folder of the application")]
        [TestCase(@"D:\Bibliothèque\Hades", "the folder of a game")]
        [TestCase(@"D:\Bibliothèque\Hades\nes", "the folder of a game")]
        public void should_find_what_forbids_the_folder_of_a_platform(string path, string name)
        {
            var conflict = Subject.FindConflict(3, path.AsOsAgnostic());

            conflict.Should().NotBeNull();
            conflict.Name.Should().Be(name);
        }

        [Test]
        public void should_find_a_conflict_with_a_recycling_bin_inside_the_folder()
        {
            Mocker.GetMock<IConfigService>().SetupGet(s => s.RecycleBin).Returns(@"D:\Jeux\nes\Corbeille".AsOsAgnostic());

            Subject.FindConflict(3, @"D:\Jeux\nes".AsOsAgnostic()).Should().Be(new PlatformFolderConflict("a parent of", "the recycling bin", @"D:\Jeux\nes\Corbeille".AsOsAgnostic()));
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(-1)]
        public void should_find_a_conflict_with_a_system_folder(int depth)
        {
            var systemFolder = OsInfo.IsWindows ? Environment.GetFolderPath(Environment.SpecialFolder.Windows) : SystemFolders.GetSystemFolders()[0];
            var path = depth switch
            {
                1 => Path.Combine(systemFolder, "nes"),
                -1 => Path.GetPathRoot(systemFolder),
                _ => systemFolder
            };

            GivenPlatformFolders();

            var conflict = Mocker.Resolve<IPlatformFolderService>().FindConflict(3, path);

            conflict.Should().NotBeNull();
        }

        // The folders of the games are still in the root folders, next to the ones of the platforms or inside
        [TestCase(@"D:\Jeux\snes2")]
        [TestCase(@"D:\Corbeille2")]
        [TestCase(@"D:\Bibliothèque")]
        [TestCase(@"F:\")]
        public void should_accept_another_folder(string path)
        {
            Subject.FindConflict(3, path.AsOsAgnostic()).Should().BeNull();
        }

        [Test]
        public void should_not_compare_a_platform_with_itself()
        {
            Subject.FindConflict(1, @"D:\Jeux\snes".AsOsAgnostic()).Should().BeNull();
            Subject.FindConflict(1, @"D:\Jeux".AsOsAgnostic()).Should().BeNull();
        }

        [Test]
        public void should_not_compare_with_a_recycling_bin_that_is_not_set()
        {
            Mocker.GetMock<IConfigService>().SetupGet(s => s.RecycleBin).Returns(string.Empty);

            Subject.FindConflict(3, @"D:\Corbeille".AsOsAgnostic()).Should().BeNull();
        }
    }
}
