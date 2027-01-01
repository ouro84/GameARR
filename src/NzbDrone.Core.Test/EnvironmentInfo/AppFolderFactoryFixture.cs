using System;
using System.IO;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Common.EnvironmentInfo;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.EnvironmentInfo
{
    [TestFixture]
    public class AppFolderFactoryFixture : CoreTest<AppFolderFactory>
    {
        private static readonly DateTime LastWrite = new(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc);

        private string _dataFolder;

        [SetUp]
        public void Setup()
        {
            UseRealDisk();

            _dataFolder = Path.Combine(TempFolder, "GameARR");

            Mocker.GetMock<IAppFolderInfo>().SetupGet(c => c.AppDataFolder).Returns(_dataFolder);
        }

        private void GivenFile(params string[] path)
        {
            var file = Path.Combine(TempFolder, Path.Combine(path));

            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            File.WriteAllText(file, $"content of {file}");
            File.SetLastWriteTimeUtc(file, LastWrite);
        }

        [Test]
        public void should_create_the_data_folder()
        {
            Subject.Register();

            Directory.Exists(_dataFolder).Should().BeTrue();
            Directory.GetFileSystemEntries(_dataFolder).Should().BeEmpty();
        }

        [TestCase("Sonarr", "sonarr")]
        [TestCase("NzbDrone", "nzbdrone")]
        public void should_leave_the_data_folder_of_another_application_untouched(string folder, string application)
        {
            GivenFile(folder, "config.xml");
            GivenFile(folder, $"{application}.db");
            GivenFile(folder, $"{application}.db-wal");
            GivenFile(folder, $"{application}.pid");
            GivenFile(folder, "bin", $"{application}.exe");
            GivenFile(folder, "Backups", "manual", $"{application}_backup_2020.zip");

            var before = FolderSnapshot.Take(Path.Combine(TempFolder, folder));

            Subject.Register();

            FolderSnapshot.Take(Path.Combine(TempFolder, folder)).Should().Equal(before);
            Directory.GetFileSystemEntries(_dataFolder).Should().BeEmpty();
        }

        [Test]
        public void should_not_take_over_the_files_of_another_application_in_the_data_folder()
        {
            GivenFile("GameARR", "nzbdrone.db");
            GivenFile("GameARR", "nzbdrone.db-wal");
            GivenFile("GameARR", "sonarr.db");
            GivenFile("GameARR", "sonarr.pid");
            GivenFile("GameARR", "sonarr_write_test.txt");

            var before = FolderSnapshot.Take(_dataFolder);

            Subject.Register();

            FolderSnapshot.Take(_dataFolder).Should().Equal(before);
        }
    }
}
