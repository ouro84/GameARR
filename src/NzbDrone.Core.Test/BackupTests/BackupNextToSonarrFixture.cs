using System;
using System.Data.SQLite;
using System.IO;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Common;
using NzbDrone.Common.EnvironmentInfo;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Backup;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.BackupTests
{
    // A real disk and a real database, with the files that Sonarr leaves in the folders both applications share
    [TestFixture]
    public class BackupNextToSonarrFixture : DbTest
    {
        private static readonly DateTime LastWrite = new(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc);

        private IAppFolderInfo _folders;
        private string _sharedTempFolder;
        private string _backupFolder;
        private BackupService _subject;

        [SetUp]
        public void Setup()
        {
            UseRealDisk();

            _sharedTempFolder = Path.Combine(TempFolder, "temp");
            _backupFolder = Path.Combine(TempFolder, "backups");

            Directory.CreateDirectory(_sharedTempFolder);

            Mocker.GetMock<IAppFolderInfo>().SetupGet(c => c.TempFolder).Returns(_sharedTempFolder);
            Mocker.GetMock<IConfigService>().SetupGet(c => c.BackupFolder).Returns(_backupFolder);
            Mocker.GetMock<IConfigService>().SetupGet(c => c.BackupRetention).Returns(28);

            Mocker.SetConstant<IArchiveService>(Mocker.Resolve<ArchiveService>());
            Mocker.SetConstant<IMakeDatabaseBackup>(Mocker.Resolve<MakeDatabaseBackup>());

            _folders = Mocker.GetMock<IAppFolderInfo>().Object;
            _subject = Mocker.Resolve<BackupService>();

            File.WriteAllText(_folders.GetConfigPath(), "<Config><Port>1111</Port></Config>");
        }

        private string GivenFile(string folder, string name, string contents = "anything")
        {
            Directory.CreateDirectory(folder);

            var path = Path.Combine(folder, name);

            File.WriteAllText(path, contents);
            File.SetLastWriteTimeUtc(path, LastWrite);

            return path;
        }

        private static string GivenSonarrDatabase(string folder, string name)
        {
            Directory.CreateDirectory(folder);

            var path = Path.Combine(folder, name);

            using var connection = new SQLiteConnection($"Data Source={path};Pooling=False");
            connection.Open();

            using var command = connection.CreateCommand();
            command.CommandText = "CREATE TABLE RootFolders (Id INTEGER PRIMARY KEY); CREATE TABLE VersionInfo (Version INTEGER)";
            command.ExecuteNonQuery();

            return path;
        }

        // SQLite adds and removes the -shm and -wal files of the open database at any time
        private string[] GetAppDataFiles()
        {
            return Directory.GetFiles(_folders.AppDataFolder)
                            .Where(f => !f.EndsWith("-shm") && !f.EndsWith("-wal"))
                            .ToArray();
        }

        private string GivenSonarrBackup(string databaseName)
        {
            var folder = Path.Combine(TempFolder, "sonarr files");
            var path = Path.Combine(TempFolder, "backup.zip");

            var config = GivenFile(folder, "config.xml", "<Config><Port>2222</Port></Config>");
            var database = GivenSonarrDatabase(folder, databaseName);

            Mocker.Resolve<ArchiveService>().CreateZip(path, [config, database]);

            return path;
        }

        [Test]
        public void should_leave_the_files_of_sonarr_untouched_when_backing_up()
        {
            GivenFile(Path.Combine(_sharedTempFolder, "sonarr_backup"), "sonarr.db");
            GivenFile(Path.Combine(_backupFolder, "scheduled"), "sonarr_backup_v4.0.0.1_2020.01.02_03.04.05.zip");
            GivenFile(Path.Combine(_backupFolder, "scheduled"), "nzbdrone_backup_2020.01.02_03.04.05.zip");

            var tempBefore = FolderSnapshot.Take(Path.Combine(_sharedTempFolder, "sonarr_backup"));
            var backupsBefore = FolderSnapshot.Take(_backupFolder);

            _subject.Backup(BackupType.Scheduled);

            FolderSnapshot.Take(Path.Combine(_sharedTempFolder, "sonarr_backup")).Should().Equal(tempBefore);
            FolderSnapshot.Take(_backupFolder).Should().Contain(backupsBefore).And.HaveCount(backupsBefore.Count + 1);
        }

        [Test]
        public void should_only_list_its_own_backups()
        {
            GivenFile(Path.Combine(_backupFolder, "scheduled"), "sonarr_backup_v4.0.0.1_2020.01.02_03.04.05.zip");
            GivenFile(Path.Combine(_backupFolder, "scheduled"), "nzbdrone_backup_2020.01.02_03.04.05.zip");

            _subject.Backup(BackupType.Manual);

            _subject.GetBackups().Should().ContainSingle().Which.Name.Should().StartWith("gamearr_backup_v");
        }

        [Test]
        public void should_delete_its_own_old_backups()
        {
            var old = GivenFile(Path.Combine(_backupFolder, "scheduled"), "gamearr_backup_v1.0.0.1_2020.01.02_03.04.05.zip");

            _subject.Backup(BackupType.Scheduled);

            File.Exists(old).Should().BeFalse();
        }

        [Test]
        public void should_restore_its_own_backup()
        {
            _subject.Backup(BackupType.Manual);

            File.WriteAllText(_folders.GetConfigPath(), "<Config><Port>3333</Port></Config>");

            _subject.Restore(Directory.GetFiles(Path.Combine(_backupFolder, "manual")).Single());

            File.ReadAllText(_folders.GetConfigPath()).Should().Contain("1111");
            File.Exists(Path.Combine(_folders.AppDataFolder, "gamearr.restore")).Should().BeTrue();
        }

        // The last name is the one of a database that somebody renamed to get it in
        [TestCase("sonarr.db")]
        [TestCase("nzbdrone.db")]
        [TestCase("gamearr.db")]
        public void should_refuse_a_backup_of_sonarr(string databaseName)
        {
            var backup = GivenSonarrBackup(databaseName);

            GivenFile(Path.Combine(_sharedTempFolder, "sonarr_backup_restore"), "sonarr.db");

            var tempBefore = FolderSnapshot.Take(_sharedTempFolder);
            var configBefore = File.ReadAllText(_folders.GetConfigPath());
            var filesBefore = GetAppDataFiles();

            Assert.Throws<RestoreBackupFailedException>(() => _subject.Restore(backup))!
                  .Message.Should().Contain("not a GameARR backup");

            FolderSnapshot.Take(_sharedTempFolder).Should().Equal(tempBefore);
            File.ReadAllText(_folders.GetConfigPath()).Should().Be(configBefore);
            GetAppDataFiles().Should().Equal(filesBefore);
        }

        [Test]
        public void should_refuse_a_database_of_sonarr_sent_alone()
        {
            var database = GivenSonarrDatabase(_sharedTempFolder, "gamearr_backup_restore.db");
            var filesBefore = GetAppDataFiles();

            Assert.Throws<RestoreBackupFailedException>(() => _subject.Restore(database))!
                  .Message.Should().Contain("not a GameARR backup");

            GetAppDataFiles().Should().Equal(filesBefore);
            Directory.GetFiles(_sharedTempFolder).Should().Equal(database);
        }
    }
}
