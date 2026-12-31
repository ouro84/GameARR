using System.IO;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Platforms;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.OrganizerTests
{
    [TestFixture]
    public class BuildFilePathFixture : CoreTest<FileNameBuilder>
    {
        private const int SnesId = 1;

        private NamingConfig _namingConfig;
        private Content _content;
        private ContentFile _contentFile;

        [SetUp]
        public void Setup()
        {
            _namingConfig = NamingConfig.Default;
            GivenPlatformFolders(@"C:\Test\snes".AsOsAgnostic());

            _content = new Content { Title = "Chrono Trigger", PlatformId = SnesId };

            _contentFile = Builder<ContentFile>.CreateNew()
                .With(s => s.SceneName = "Chrono.Trigger.USA.SNES-RlsGrp")
                .Build();

            Mocker.GetMock<INamingConfigService>()
                  .Setup(c => c.GetConfig()).Returns(_namingConfig);

            Mocker.GetMock<IPlatformService>()
                  .Setup(s => s.GetById(SnesId))
                  .Returns(new Platform { Id = SnesId, Key = "snes", Name = "SNES" });
        }

        [TestCase(false, ".sfc", @"C:\Test\snes\Chrono Trigger (1995).sfc")]
        [TestCase(true, "", @"C:\Test\snes\Chrono Trigger (1995)")]
        [TestCase(true, ".m3u", @"C:\Test\snes\Chrono Trigger (1995).m3u")]
        public void should_put_the_game_directly_in_the_folder_of_its_platform(bool isFolder, string extension, string expectedPath)
        {
            _contentFile.IsFolder = isFolder;

            var game = new Game { Title = "Chrono Trigger", Year = 1995 };

            Subject.BuildFilePath(_content, game, _contentFile, extension).Should().Be(expectedPath.AsOsAgnostic());
        }

        [Test]
        public void should_not_end_the_name_of_a_folder_with_a_dot()
        {
            _contentFile.IsFolder = true;

            Subject.BuildFilePath(_content, new Game { Title = "Super Mario Bros." }, _contentFile, "").Should().Be(@"C:\Test\snes\Super Mario Bros".AsOsAgnostic());
        }

        [Test]
        public void should_not_build_a_path_without_the_folder_of_the_platform()
        {
            _content.PlatformId = 4;

            Assert.Throws<PlatformFolderException>(() => Subject.BuildFilePath(_content, new Game { Title = "Chrono Trigger" }, _contentFile, ".sfc"));
        }

        // The settings refuse this format, but the database may already hold it
        [Test]
        public void should_not_build_a_path_in_a_subfolder()
        {
            _namingConfig.StandardContentFormat = "{Platform}\\{Game Title}";

            Assert.Throws<PlatformFolderException>(() => Subject.BuildFilePath(_content, new Game { Title = "Chrono Trigger" }, _contentFile, ".sfc"));
        }

        [TestCase("Chrono Trigger.m3u", ".m3u", "Chrono Trigger.m3u")]
        [TestCase("Chrono Trigger.m3u", "", "Chrono Trigger")]
        [TestCase("Chrono Trigger.PS3", ".ps3", "Chrono Trigger.ps3")]
        [TestCase("Vol. 2", ".m3u", "Vol. 2.m3u")]
        public void should_give_one_suffix_to_a_folder_that_keeps_its_name(string name, string extension, string expectedName)
        {
            _namingConfig.RenameContents = false;
            _contentFile.IsFolder = true;
            _contentFile.SceneName = null;
            _contentFile.RelativePath = name;

            Path.GetFileName(Subject.BuildFilePath(_content, new Game { Title = "Chrono Trigger" }, _contentFile, extension)).Should().Be(expectedName);
        }

        [Test]
        public void should_keep_the_original_name_when_renaming_is_disabled()
        {
            _namingConfig.RenameContents = false;

            var game = new Game { Title = "Chrono Trigger" };

            Subject.BuildFilePath(_content, game, _contentFile, ".sfc")
                   .Should().Be(@"C:\Test\snes\Chrono.Trigger.USA.SNES-RlsGrp.sfc".AsOsAgnostic());
        }
    }
}
