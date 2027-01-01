using System.IO;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Backup;
using NzbDrone.Test.Common;
using Sonarr.Http.Frontend.Mappers;

namespace Sonarr.Http.Test.Frontend.Mappers
{
    [TestFixture]
    public class BackupFileMapperFixture : TestBase<BackupFileMapper>
    {
        private string _backupFolder;

        [SetUp]
        public void Setup()
        {
            _backupFolder = Path.Combine(TempFolder, "Backups");
        }

        [Test]
        public void should_resolve_backup_path_without_trailing_separator()
        {
            Mocker.GetMock<IBackupService>()
                .Setup(c => c.GetBackupFolder())
                .Returns(_backupFolder);

            var expected = Path.Combine(_backupFolder, "manual", "gamearr_backup_2024.zip");

            Subject.Map("/backup/manual/gamearr_backup_2024.zip").Should().Be(expected);
        }

        [Test]
        public void should_resolve_backup_path_with_trailing_separator()
        {
            Mocker.GetMock<IBackupService>()
                .Setup(c => c.GetBackupFolder())
                .Returns(_backupFolder + Path.DirectorySeparatorChar);

            var expected = Path.Combine(_backupFolder, "manual", "gamearr_backup_2024.zip");

            Subject.Map("/backup/manual/gamearr_backup_2024.zip").Should().Be(expected);
        }

        [TestCase("sonarr_backup_v4.0.0.1_2024.01.02_03.04.05.zip")]
        [TestCase("nzbdrone_backup_2024.zip")]
        [TestCase("not_gamearr_backup_2024.zip")]
        [TestCase("gamearr_backup_2024.zip.txt")]
        public void should_not_handle_the_file_of_another_application(string name)
        {
            Subject.CanHandle($"/backup/manual/{name}").Should().BeFalse();
        }

        [Test]
        public void should_handle_its_own_backup()
        {
            Subject.CanHandle("/backup/manual/gamearr_backup_v1.0.0.1_2024.01.02_03.04.05.zip").Should().BeTrue();
        }

        [Test]
        public void should_return_null_when_resource_url_traverses_outside_backup_folder()
        {
            Mocker.GetMock<IBackupService>()
                .Setup(c => c.GetBackupFolder())
                .Returns(_backupFolder);

            Subject.Map("/backup/../gamearr.db").Should().BeNull();
        }
    }
}
