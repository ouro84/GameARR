using System;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles.EpisodeImport.Specifications;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.EpisodeImport.Specifications
{
    [TestFixture]
    public class MatchesFolderSpecificationFixture : CoreTest<MatchesFolderSpecification>
    {
        private LocalContent _localContent;

        [SetUp]
        public void Setup()
        {
            _localContent = Builder<LocalContent>.CreateNew()
                                                 .With(l => l.Path = @"C:\Test\Unsorted\Series.Title.S01E01.720p.HDTV-Sonarr\S01E05.mkv".AsOsAgnostic())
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

        private void GivenEpisodes(ParsedContentInfo parsedContentInfo, int[] episodeNumbers)
        {
            var seasonNumber = parsedContentInfo.PlatformIds.First();

            var episodes = episodeNumbers.Select(n =>
                Builder<Content>.CreateNew()
                                .With(e => e.Id = (seasonNumber * 10) + n)
                                .With(e => e.PlatformId = seasonNumber)
                                .With(e => e.ContentNumber = n)
                                .Build())
            .ToList();

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.GetContents(parsedContentInfo, It.IsAny<Game>(), true, null))
                  .Returns(episodes);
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
            _localContent.Path = @"C:\Test\Unsorted\Series.Title\S01E01.mkv".AsOsAgnostic();
            _localContent.FolderContentInfo = null;

            Subject.IsSatisfiedBy(_localContent, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_accepted_if_file_name_is_not_parseable()
        {
            _localContent.Path = @"C:\Test\Unsorted\Series.Title.S01E01\AFDAFD.mkv".AsOsAgnostic();
            _localContent.FileContentInfo = null;

            Subject.IsSatisfiedBy(_localContent, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_should_be_accepted_for_full_season()
        {
            _localContent.Path = @"C:\Test\Unsorted\Series.Title.S01\S01E01.mkv".AsOsAgnostic();
            _localContent.FolderContentInfo.ContentNumbers = Array.Empty<int>();
            _localContent.FolderContentInfo.FullPort = true;

            GivenEpisodes(_localContent.FileContentInfo, _localContent.FileContentInfo.ContentNumbers);
            GivenEpisodes(_localContent.FolderContentInfo, [1, 2, 3, 4, 5]);

            Subject.IsSatisfiedBy(_localContent, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_accepted_if_file_and_folder_have_the_same_episode()
        {
            _localContent.FileContentInfo.ContentNumbers = [1];
            _localContent.FolderContentInfo.ContentNumbers = [1];
            _localContent.Path = @"C:\Test\Unsorted\Series.Title.S01E01.720p.HDTV-Sonarr\S01E01.mkv".AsOsAgnostic();

            GivenEpisodes(_localContent.FileContentInfo, _localContent.FileContentInfo.ContentNumbers);
            GivenEpisodes(_localContent.FolderContentInfo, _localContent.FolderContentInfo.ContentNumbers);

            Subject.IsSatisfiedBy(_localContent, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_accepted_if_file_is_one_episode_in_folder()
        {
            _localContent.FileContentInfo.ContentNumbers = [1];
            _localContent.FolderContentInfo.ContentNumbers = [1];
            _localContent.Path = @"C:\Test\Unsorted\Series.Title.S01E01E02.720p.HDTV-Sonarr\S01E01.mkv".AsOsAgnostic();

            GivenEpisodes(_localContent.FileContentInfo, _localContent.FileContentInfo.ContentNumbers);
            GivenEpisodes(_localContent.FolderContentInfo, _localContent.FolderContentInfo.ContentNumbers);

            Subject.IsSatisfiedBy(_localContent, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_disregard_subfolder()
        {
            _localContent.FileContentInfo.ContentNumbers = [5, 6];
            _localContent.FolderContentInfo.ContentNumbers = [1, 2];
            _localContent.Path = @"C:\Test\Unsorted\Series.Title.S01E01E02.720p.HDTV-Sonarr\S01E05E06.mkv".AsOsAgnostic();

            GivenEpisodes(_localContent.FileContentInfo, _localContent.FileContentInfo.ContentNumbers);
            GivenEpisodes(_localContent.FolderContentInfo, _localContent.FolderContentInfo.ContentNumbers);

            Subject.IsSatisfiedBy(_localContent, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_be_rejected_if_file_and_folder_do_not_have_same_episode()
        {
            _localContent.Path = @"C:\Test\Unsorted\Series.Title.S01E01.720p.HDTV-Sonarr\S01E05.mkv".AsOsAgnostic();

            GivenEpisodes(_localContent.FileContentInfo, _localContent.FileContentInfo.ContentNumbers);
            GivenEpisodes(_localContent.FolderContentInfo, _localContent.FolderContentInfo.ContentNumbers);

            Subject.IsSatisfiedBy(_localContent, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_be_rejected_if_file_and_folder_do_not_have_the_same_episodes()
        {
            _localContent.FileContentInfo.ContentNumbers = [5, 6];
            _localContent.FolderContentInfo.ContentNumbers = [1, 2];
            _localContent.Path = @"C:\Test\Unsorted\Series.Title.S01E01E02.720p.HDTV-Sonarr\S01E05E06.mkv".AsOsAgnostic();

            GivenEpisodes(_localContent.FileContentInfo, _localContent.FileContentInfo.ContentNumbers);
            GivenEpisodes(_localContent.FolderContentInfo, _localContent.FolderContentInfo.ContentNumbers);

            Subject.IsSatisfiedBy(_localContent, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_be_rejected_if_file_and_folder_do_not_have_episodes_from_the_same_season()
        {
            _localContent.FileContentInfo.PlatformIds = [2];
            _localContent.FileContentInfo.ContentNumbers = [1];

            _localContent.FolderContentInfo.FullPort = true;
            _localContent.FolderContentInfo.PlatformIds = [1];
            _localContent.FolderContentInfo.ContentNumbers = [1, 2];

            GivenEpisodes(_localContent.FileContentInfo, _localContent.FileContentInfo.ContentNumbers);
            GivenEpisodes(_localContent.FolderContentInfo, _localContent.FolderContentInfo.ContentNumbers);

            _localContent.Path = @"C:\Test\Unsorted\Series.Title.S01.720p.HDTV-Sonarr\S02E01.mkv".AsOsAgnostic();

            Subject.IsSatisfiedBy(_localContent, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_be_rejected_if_file_and_folder_do_not_have_episodes_from_the_same_partial_season()
        {
            _localContent.FileContentInfo.PlatformIds = [2];
            _localContent.FileContentInfo.ContentNumbers = [1];

            _localContent.FolderContentInfo.PlatformIds = [1];
            _localContent.FolderContentInfo.ContentNumbers = [1, 2];

            GivenEpisodes(_localContent.FileContentInfo, _localContent.FileContentInfo.ContentNumbers);
            GivenEpisodes(_localContent.FolderContentInfo, _localContent.FolderContentInfo.ContentNumbers);

            _localContent.Path = @"C:\Test\Unsorted\Series.Title.S01.720p.HDTV-Sonarr\S02E01.mkv".AsOsAgnostic();

            Subject.IsSatisfiedBy(_localContent, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_be_accepted_if_file_and_folder_have_episodes_from_the_same_season()
        {
            _localContent.FileContentInfo.PlatformIds = [1];
            _localContent.FileContentInfo.ContentNumbers = [1];

            _localContent.FolderContentInfo.FullPort = true;
            _localContent.FolderContentInfo.PlatformIds = [1];
            _localContent.FolderContentInfo.ContentNumbers = [1, 2];

            GivenEpisodes(_localContent.FileContentInfo, _localContent.FileContentInfo.ContentNumbers);
            GivenEpisodes(_localContent.FolderContentInfo, _localContent.FolderContentInfo.ContentNumbers);

            _localContent.Path = @"C:\Test\Unsorted\Series.Title.S01.720p.HDTV-Sonarr\S01E01.mkv".AsOsAgnostic();

            Subject.IsSatisfiedBy(_localContent, null).Accepted.Should().BeTrue();
        }
    }
}
