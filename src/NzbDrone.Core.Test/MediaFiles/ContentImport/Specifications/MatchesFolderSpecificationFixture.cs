using System;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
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
            _localContent = Builder<LocalContent>.CreateNew()
                                                 .With(l => l.Path = @"C:\Test\Unsorted\Game.Title.S01E01.720p.HDTV-Sonarr\S01E05.mkv".AsOsAgnostic())
                                                 .With(l => l.FileContentInfo =
                                                     Builder<ParsedContentInfo>.CreateNew()
                                                                               .With(p => p.ContentNumbers = [5])
                                                                               .With(p => p.PlatformIds = [1])
                                                                               .With(p => p.FullPort = false)
                                                                               .Build())
                                                 .With(l => l.FolderContentInfo =
                                                     Builder<ParsedContentInfo>.CreateNew()
                                                                               .With(p => p.ContentNumbers = [1])
                                                                               .With(p => p.PlatformIds = [1])
                                                                               .With(p => p.FullPort = false)
                                                                               .Build())
                                                 .Build();
        }

        private void GivenContents(ParsedContentInfo parsedContentInfo, int[] contentNumbers)
        {
            var platformId = parsedContentInfo.PlatformIds.First();

            var contents = contentNumbers.Select(n =>
                Builder<Content>.CreateNew()
                                .With(e => e.Id = (platformId * 10) + n)
                                .With(e => e.PlatformId = platformId)
                                .With(e => e.ContentNumber = n)
                                .Build())
            .ToList();

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.GetContents(parsedContentInfo, It.IsAny<Game>(), true, null))
                  .Returns(contents);
        }

        [Test]
        public void should_be_accepted_for_existing_file()
        {
            _localContent.ExistingFile = true;

            Subject.IsSatisfiedBy(_localContent, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_accepted_if_folder_name_is_not_parseable()
        {
            _localContent.Path = @"C:\Test\Unsorted\Game.Title\S01E01.mkv".AsOsAgnostic();
            _localContent.FolderContentInfo = null;

            Subject.IsSatisfiedBy(_localContent, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_accepted_if_file_name_is_not_parseable()
        {
            _localContent.Path = @"C:\Test\Unsorted\Game.Title.S01E01\AFDAFD.mkv".AsOsAgnostic();
            _localContent.FileContentInfo = null;

            Subject.IsSatisfiedBy(_localContent, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_should_be_accepted_for_full_port()
        {
            _localContent.Path = @"C:\Test\Unsorted\Game.Title.S01\S01E01.mkv".AsOsAgnostic();
            _localContent.FolderContentInfo.ContentNumbers = Array.Empty<int>();
            _localContent.FolderContentInfo.FullPort = true;

            GivenContents(_localContent.FileContentInfo, _localContent.FileContentInfo.ContentNumbers);
            GivenContents(_localContent.FolderContentInfo, [1, 2, 3, 4, 5]);

            Subject.IsSatisfiedBy(_localContent, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_accepted_if_file_and_folder_have_the_same_content()
        {
            _localContent.FileContentInfo.ContentNumbers = [1];
            _localContent.FolderContentInfo.ContentNumbers = [1];
            _localContent.Path = @"C:\Test\Unsorted\Game.Title.S01E01.720p.HDTV-Sonarr\S01E01.mkv".AsOsAgnostic();

            GivenContents(_localContent.FileContentInfo, _localContent.FileContentInfo.ContentNumbers);
            GivenContents(_localContent.FolderContentInfo, _localContent.FolderContentInfo.ContentNumbers);

            Subject.IsSatisfiedBy(_localContent, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_accepted_if_file_is_one_content_in_folder()
        {
            _localContent.FileContentInfo.ContentNumbers = [1];
            _localContent.FolderContentInfo.ContentNumbers = [1];
            _localContent.Path = @"C:\Test\Unsorted\Game.Title.S01E01E02.720p.HDTV-Sonarr\S01E01.mkv".AsOsAgnostic();

            GivenContents(_localContent.FileContentInfo, _localContent.FileContentInfo.ContentNumbers);
            GivenContents(_localContent.FolderContentInfo, _localContent.FolderContentInfo.ContentNumbers);

            Subject.IsSatisfiedBy(_localContent, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_disregard_subfolder()
        {
            _localContent.FileContentInfo.ContentNumbers = [5, 6];
            _localContent.FolderContentInfo.ContentNumbers = [1, 2];
            _localContent.Path = @"C:\Test\Unsorted\Game.Title.S01E01E02.720p.HDTV-Sonarr\S01E05E06.mkv".AsOsAgnostic();

            GivenContents(_localContent.FileContentInfo, _localContent.FileContentInfo.ContentNumbers);
            GivenContents(_localContent.FolderContentInfo, _localContent.FolderContentInfo.ContentNumbers);

            Subject.IsSatisfiedBy(_localContent, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_be_rejected_if_file_and_folder_do_not_have_same_content()
        {
            _localContent.Path = @"C:\Test\Unsorted\Game.Title.S01E01.720p.HDTV-Sonarr\S01E05.mkv".AsOsAgnostic();

            GivenContents(_localContent.FileContentInfo, _localContent.FileContentInfo.ContentNumbers);
            GivenContents(_localContent.FolderContentInfo, _localContent.FolderContentInfo.ContentNumbers);

            Subject.IsSatisfiedBy(_localContent, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_be_rejected_if_file_and_folder_do_not_have_the_same_contents()
        {
            _localContent.FileContentInfo.ContentNumbers = [5, 6];
            _localContent.FolderContentInfo.ContentNumbers = [1, 2];
            _localContent.Path = @"C:\Test\Unsorted\Game.Title.S01E01E02.720p.HDTV-Sonarr\S01E05E06.mkv".AsOsAgnostic();

            GivenContents(_localContent.FileContentInfo, _localContent.FileContentInfo.ContentNumbers);
            GivenContents(_localContent.FolderContentInfo, _localContent.FolderContentInfo.ContentNumbers);

            Subject.IsSatisfiedBy(_localContent, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_be_rejected_if_file_and_folder_do_not_have_contents_from_the_same_port()
        {
            _localContent.FileContentInfo.PlatformIds = [2];
            _localContent.FileContentInfo.ContentNumbers = [1];

            _localContent.FolderContentInfo.FullPort = true;
            _localContent.FolderContentInfo.PlatformIds = [1];
            _localContent.FolderContentInfo.ContentNumbers = [1, 2];

            GivenContents(_localContent.FileContentInfo, _localContent.FileContentInfo.ContentNumbers);
            GivenContents(_localContent.FolderContentInfo, _localContent.FolderContentInfo.ContentNumbers);

            _localContent.Path = @"C:\Test\Unsorted\Game.Title.S01.720p.HDTV-Sonarr\S02E01.mkv".AsOsAgnostic();

            Subject.IsSatisfiedBy(_localContent, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_be_rejected_if_file_and_folder_do_not_have_contents_from_the_same_partial_port()
        {
            _localContent.FileContentInfo.PlatformIds = [2];
            _localContent.FileContentInfo.ContentNumbers = [1];

            _localContent.FolderContentInfo.PlatformIds = [1];
            _localContent.FolderContentInfo.ContentNumbers = [1, 2];

            GivenContents(_localContent.FileContentInfo, _localContent.FileContentInfo.ContentNumbers);
            GivenContents(_localContent.FolderContentInfo, _localContent.FolderContentInfo.ContentNumbers);

            _localContent.Path = @"C:\Test\Unsorted\Game.Title.S01.720p.HDTV-Sonarr\S02E01.mkv".AsOsAgnostic();

            Subject.IsSatisfiedBy(_localContent, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_be_accepted_if_file_and_folder_have_contents_from_the_same_port()
        {
            _localContent.FileContentInfo.PlatformIds = [1];
            _localContent.FileContentInfo.ContentNumbers = [1];

            _localContent.FolderContentInfo.FullPort = true;
            _localContent.FolderContentInfo.PlatformIds = [1];
            _localContent.FolderContentInfo.ContentNumbers = [1, 2];

            GivenContents(_localContent.FileContentInfo, _localContent.FileContentInfo.ContentNumbers);
            GivenContents(_localContent.FolderContentInfo, _localContent.FolderContentInfo.ContentNumbers);

            _localContent.Path = @"C:\Test\Unsorted\Game.Title.S01.720p.HDTV-Sonarr\S01E01.mkv".AsOsAgnostic();

            Subject.IsSatisfiedBy(_localContent, null).Accepted.Should().BeTrue();
        }
    }
}
