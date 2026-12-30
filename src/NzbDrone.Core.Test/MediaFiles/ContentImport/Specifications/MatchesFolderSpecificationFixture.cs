using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles.ContentImport;
using NzbDrone.Core.MediaFiles.ContentImport.Specifications;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.ContentImport.Specifications
{
    [TestFixture]
    public class MatchesFolderSpecificationFixture : CoreTest<MatchesFolderSpecification>
    {
        private LocalContent _localContent;

        [SetUp]
        public void Setup()
        {
            _localContent = new LocalContent
            {
                Path = @"C:\Test\Unsorted\[PS2] Resident Evil 4 [EU-MULTI] ISO\re4.mkv".AsOsAgnostic(),
                FolderContentInfo = GameReleaseParser.Parse("[PS2] Resident Evil 4 [EU-MULTI] ISO"),
                FileContentInfo = GameReleaseParser.Parse("re4")
            };
        }

        private void GivenContents(ParsedContentInfo parsedContentInfo, params int[] contentIds)
        {
            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.GetContents(parsedContentInfo, It.IsAny<Game>(), null))
                  .Returns(contentIds.Select(id => new Content { Id = id }).ToList());
        }

        private void VerifyAccepted()
        {
            Subject.IsSatisfiedBy(_localContent, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_accept_an_existing_file()
        {
            _localContent.ExistingFile = true;
            GivenContents(_localContent.FolderContentInfo, 1);
            GivenContents(_localContent.FileContentInfo, 2);

            VerifyAccepted();
        }

        [Test]
        public void should_accept_when_the_folder_or_the_file_was_not_parsed()
        {
            _localContent.FileContentInfo = null;
            VerifyAccepted();

            _localContent.FolderContentInfo = null;
            VerifyAccepted();
        }

        [Test]
        public void should_accept_when_the_folder_names_no_content()
        {
            GivenContents(_localContent.FolderContentInfo);
            GivenContents(_localContent.FileContentInfo, 1);

            VerifyAccepted();
        }

        [Test]
        public void should_accept_the_content_of_the_folder()
        {
            GivenContents(_localContent.FolderContentInfo, 1);
            GivenContents(_localContent.FileContentInfo, 1);

            VerifyAccepted();
        }

        [Test]
        public void should_reject_a_file_of_another_port()
        {
            GivenContents(_localContent.FolderContentInfo, 1);
            GivenContents(_localContent.FileContentInfo, 2);

            Subject.IsSatisfiedBy(_localContent, null).Reason.Should().Be(ImportRejectionReason.ContentUnexpected);
        }
    }
}
