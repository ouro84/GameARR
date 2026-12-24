using System.Collections.Generic;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Download;
using NzbDrone.Core.History;
using NzbDrone.Core.MediaFiles.ContentImport.Specifications;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.ContentImport.Specifications
{
    [TestFixture]
    public class MatchesGrabSpecificationFixture : CoreTest<MatchesGrabSpecification>
    {
        private Content _content1;
        private Content _content2;
        private Content _content3;
        private LocalContent _localContent;
        private DownloadClientItem _downloadClientItem;

        [SetUp]
        public void Setup()
        {
            _content1 = Builder<Content>.CreateNew()
                .With(e => e.Id = 1)
                .Build();

            _content2 = Builder<Content>.CreateNew()
                .With(e => e.Id = 2)
                .Build();

            _content3 = Builder<Content>.CreateNew()
                .With(e => e.Id = 3)
                .Build();

            _localContent = Builder<LocalContent>.CreateNew()
                                                 .With(l => l.Path = @"C:\Test\Unsorted\Game.Title.S01E01.720p.HDTV-Sonarr\S01E05.mkv".AsOsAgnostic())
                                                 .With(l => l.Contents = new List<Content> { _content1 })
                                                 .With(l => l.Release = null)
                                                 .Build();

            _downloadClientItem = Builder<DownloadClientItem>.CreateNew().Build();
        }

        private void GivenHistoryForContents(params Content[] contents)
        {
            if (contents.Empty())
            {
                return;
            }

            var grabbedHistories = Builder<ContentHistory>.CreateListOfSize(contents.Length)
                .All()
                .With(h => h.EventType == ContentHistoryEventType.Grabbed)
                .BuildList();

            for (var i = 0; i < grabbedHistories.Count; i++)
            {
                grabbedHistories[i].ContentId = contents[i].Id;
            }

            _localContent.Release = new GrabbedReleaseInfo(grabbedHistories);
        }

        [Test]
        public void should_be_accepted_for_existing_file()
        {
            _localContent.ExistingFile = true;

            Subject.IsSatisfiedBy(_localContent, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_accepted_if_no_download_client_item()
        {
            Subject.IsSatisfiedBy(_localContent, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_accepted_if_no_grabbed_release_info()
        {
            GivenHistoryForContents();

            Subject.IsSatisfiedBy(_localContent, _downloadClientItem).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_accepted_if_file_content_matches_single_grabbed_release_info()
        {
            GivenHistoryForContents(_content1);

            Subject.IsSatisfiedBy(_localContent, _downloadClientItem).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_accepted_if_file_content_is_in_multi_content_grabbed_release_info()
        {
            GivenHistoryForContents(_content1, _content2);

            Subject.IsSatisfiedBy(_localContent, _downloadClientItem).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_rejected_if_file_content_does_not_match_single_grabbed_release_info()
        {
            GivenHistoryForContents(_content2);

            Subject.IsSatisfiedBy(_localContent, _downloadClientItem).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_be_rejected_if_file_content_is_not_in_multi_content_grabbed_release_info()
        {
            GivenHistoryForContents(_content2, _content3);

            Subject.IsSatisfiedBy(_localContent, _downloadClientItem).Accepted.Should().BeFalse();
        }
    }
}
