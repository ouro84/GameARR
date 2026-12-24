using System;
using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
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
    public class AlreadyImportedSpecificationFixture : CoreTest<AlreadyImportedSpecification>
    {
        private Game _game;
        private Content _content;
        private LocalContent _localContent;
        private DownloadClientItem _downloadClientItem;

        [SetUp]
        public void Setup()
        {
            _game = Builder<Game>.CreateNew()
                                     .With(s => s.Path = @"C:\Test\TV\30 Rock".AsOsAgnostic())
                                     .Build();

            _content = Builder<Content>.CreateNew()
                .With(e => e.PlatformId = 1)
                .With(e => e.ReleaseDate = DateTime.UtcNow)
                .Build();

            _localContent = new LocalContent
                                {
                                    Path = @"C:\Test\Unsorted\30 Rock\30.rock.s01e01.avi".AsOsAgnostic(),
                                    Contents = new List<Content> { _content },
                                    Game = _game
                                };

            _downloadClientItem = Builder<DownloadClientItem>.CreateNew()
                .Build();
        }

        private void GivenHistory(List<ContentHistory> history)
        {
            Mocker.GetMock<IHistoryService>()
                .Setup(s => s.FindByContentId(It.IsAny<int>()))
                .Returns(history);
        }

        [Test]
        public void should_accepted_if_download_client_item_is_null()
        {
            Subject.IsSatisfiedBy(_localContent, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_accept_if_content_does_not_have_file()
        {
            _content.ContentFileId = 0;

            Subject.IsSatisfiedBy(_localContent, _downloadClientItem).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_accept_if_content_has_not_been_imported()
        {
            var history = Builder<ContentHistory>.CreateListOfSize(1)
                .All()
                .With(h => h.ContentId = _content.Id)
                .With(h => h.EventType = ContentHistoryEventType.Grabbed)
                .Build()
                .ToList();

            GivenHistory(history);

            Subject.IsSatisfiedBy(_localContent, _downloadClientItem).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_accept_if_content_was_grabbed_after_being_imported()
        {
            var history = Builder<ContentHistory>.CreateListOfSize(3)
                .All()
                .With(h => h.ContentId = _content.Id)
                .TheFirst(1)
                .With(h => h.EventType = ContentHistoryEventType.Grabbed)
                .With(h => h.Date = DateTime.UtcNow)
                .TheNext(1)
                .With(h => h.EventType = ContentHistoryEventType.DownloadFolderImported)
                .With(h => h.Date = DateTime.UtcNow.AddDays(-1))
                .TheNext(1)
                .With(h => h.EventType = ContentHistoryEventType.Grabbed)
                .With(h => h.Date = DateTime.UtcNow.AddDays(-2))
                .Build()
                .ToList();

            GivenHistory(history);

            Subject.IsSatisfiedBy(_localContent, _downloadClientItem).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_reject_if_content_imported_after_being_grabbed()
        {
            var history = Builder<ContentHistory>.CreateListOfSize(2)
                .All()
                .With(h => h.ContentId = _content.Id)
                .TheFirst(1)
                .With(h => h.EventType = ContentHistoryEventType.DownloadFolderImported)
                .With(h => h.Date = DateTime.UtcNow.AddDays(-1))
                .TheNext(1)
                .With(h => h.EventType = ContentHistoryEventType.Grabbed)
                .With(h => h.Date = DateTime.UtcNow.AddDays(-2))
                .Build()
                .ToList();

            GivenHistory(history);

            Subject.IsSatisfiedBy(_localContent, _downloadClientItem).Accepted.Should().BeFalse();
        }
    }
}
