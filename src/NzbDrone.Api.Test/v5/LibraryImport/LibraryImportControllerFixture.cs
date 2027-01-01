using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles.LibraryImport;
using NzbDrone.Test.Common;
using Sonarr.Api.V5.LibraryImport;

namespace NzbDrone.Api.Test.v5.LibraryImport;

[TestFixture]
public class LibraryImportControllerFixture : TestBase<LibraryImportController>
{
    [TestCase(true)]
    [TestCase(false)]
    public void should_give_the_elements_of_the_folder(bool includeFolderSizes)
    {
        var folder = new LibraryFolder
        {
            PlatformId = 3,
            UnusableReason = "Reason",
            Elements = [new LibraryElement { Name = "Hades (2020)", IsFolder = true, Size = 5, Title = "Hades", Year = 2020, GameId = 7, HasFile = true }]
        };

        Mocker.GetMock<ILibraryImportService>().Setup(s => s.GetFolder(3, includeFolderSizes)).Returns(folder);

        Subject.GetFolder(3, includeFolderSizes).Value.Should().BeEquivalentTo(folder);
    }
}
