using System.IO;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.MediaFiles.ContentImport;
using NzbDrone.Core.MediaFiles.ContentImport.Manual;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.ContentImport.Manual
{
    // The user chooses in the folder of a Platform, that two Games and unknown elements share
    [TestFixture]
    public class ManualImportLibraryFixture : LibraryTest<ManualImportService>
    {
        private static readonly string[] AllFiles = ["ps2/Celeste (2018).iso", "ps2/Tunic (2022).iso", "ps2/Mystery/disc.iso"];

        [SetUp]
        public void Setup()
        {
            UseRealImport();
            GivenRecycleBin();
            GivenFiles(AllFiles);
            GivenLinked(Celeste, "ps2/Celeste (2018).iso");

            Mocker.GetMock<ILocalContentCustomFormatCalculationService>()
                  .Setup(s => s.ParseContentCustomFormats(It.IsAny<LocalContent>()))
                  .Returns([]);
            Mocker.SetConstant<ICustomFormatCalculationService>(Mocker.Resolve<CustomFormatCalculationService>());
        }

        private void Import(string path, Game game, ImportMode importMode = ImportMode.Auto)
        {
            Subject.Execute(new ManualImportCommand
            {
                Files = [new ManualImportFile { Path = path, GameId = game.Id, ContentIds = [GetContent(game, Ps2Id).Id] }],
                ImportMode = importMode
            });
        }

        [Test]
        public void should_not_give_a_game_the_element_of_another_game([Values(ImportMode.Auto, ImportMode.Move, ImportMode.Copy)] ImportMode importMode)
        {
            Import(GetPath("ps2/Celeste (2018).iso"), Hades, importMode);

            GetLinkedName(Celeste, Ps2Id).Should().Be("Celeste (2018).iso");
            GetLinkedName(Hades, Ps2Id).Should().BeNull();
            Files.Should().ContainSingle();
            LibraryFiles.Should().BeEquivalentTo(AllFiles);

            ExceptionVerification.IgnoreWarns();
        }

        [TestCase("Tunic (2022).iso")]
        [TestCase("Mystery")]
        public void should_link_an_unknown_element_where_it_is(string name)
        {
            Import(GetPath($"ps2/{name}"), Hades, ImportMode.Move);

            GetLinkedName(Hades, Ps2Id).Should().Be(name);
            GetLinkedName(Celeste, Ps2Id).Should().Be("Celeste (2018).iso");
            LibraryFiles.Should().BeEquivalentTo(AllFiles);
        }

        // Only the element itself can be linked, not what a folder of the library holds
        [Test]
        public void should_not_link_a_file_inside_an_element()
        {
            Import(GetPath("ps2/Mystery/disc.iso"), Hades, ImportMode.Move);

            GetLinkedName(Hades, Ps2Id).Should().BeNull();
            LibraryFiles.Should().BeEquivalentTo(AllFiles);

            ExceptionVerification.IgnoreWarns();
        }

        [Test]
        public void should_only_offer_a_game_its_files_and_the_elements_that_no_game_has()
        {
            Subject.GetMediaFiles(Hades.Id, null).Select(i => i.RelativePath).Should().BeEquivalentTo("Tunic (2022).iso", "Mystery");
            Subject.GetMediaFiles(Celeste.Id, null).Select(i => i.RelativePath).Should().BeEquivalentTo("Celeste (2018).iso", "Tunic (2022).iso", "Mystery");
        }

        [TestCase(true, "Tunic (2022).iso", "Mystery")]
        [TestCase(false, "Celeste (2018).iso", "Tunic (2022).iso", "Mystery")]
        public void should_list_each_element_of_the_folder_of_a_platform(bool filterExistingFiles, params string[] expected)
        {
            Subject.GetMediaFiles(GetPath("ps2"), null, null, filterExistingFiles).Select(i => i.RelativePath).Should().BeEquivalentTo(expected);
        }

        [Test]
        public void should_offer_nothing_of_a_folder_that_may_be_unplugged()
        {
            Directory.Delete(GetPath("ps2"), true);
            Directory.CreateDirectory(GetPath("ps2"));

            Subject.GetMediaFiles(Hades.Id, null).Should().BeEmpty();
        }
    }
}
