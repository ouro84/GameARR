using System;
using System.Collections.Generic;
using System.IO;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.DecisionEngine.Specifications.RssSync;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.DecisionEngineTests.RssSync
{
    [TestFixture]
    public class DeletedContentFileSpecificationFixture : CoreTest<DeletedContentFileSpecification>
    {
        private readonly string _folder = @"C:\Games\switch".AsOsAgnostic();

        private RemoteContent _parseResultMulti;
        private RemoteContent _parseResultSingle;
        private ContentFile _firstFile;
        private ContentFile _secondFile;

        [SetUp]
        public void Setup()
        {
            GivenPlatformFolders(_folder);

            _firstFile = new ContentFile
            {
                Id = 1,
                PlatformId = 1,
                RelativePath = "Hollow Knight.nsp",
                DateAdded = DateTime.Now
            };
            _secondFile = new ContentFile
            {
                Id = 2,
                PlatformId = 1,
                RelativePath = "Hades.nsp",
                DateAdded = DateTime.Now
            };

            var singleContentList = new List<Content> { new Content { ContentFile = _firstFile, ContentFileId = 1, PlatformId = 1 } };
            var doubleContentList = new List<Content>
            {
                new Content { ContentFile = _firstFile, ContentFileId = 1, PlatformId = 1 },
                new Content { ContentFile = _secondFile, ContentFileId = 2, PlatformId = 1 }
            };

            var fakeGame = Builder<Game>.CreateNew().Build();

            _parseResultMulti = new RemoteContent
            {
                Game = fakeGame,
                ParsedContentInfo = new ParsedContentInfo(),
                Contents = doubleContentList
            };

            _parseResultSingle = new RemoteContent
            {
                Game = fakeGame,
                ParsedContentInfo = new ParsedContentInfo(),
                Contents = singleContentList
            };

            GivenUnmonitorDeletedContents(true);
        }

        private void GivenUnmonitorDeletedContents(bool enabled)
        {
            Mocker.GetMock<IConfigService>()
                  .SetupGet(v => v.AutoUnmonitorPreviouslyDownloadedContents)
                  .Returns(enabled);
        }

        private void WithExistingFile(ContentFile contentFile)
        {
            var path = Path.Combine(_folder, contentFile.RelativePath);

            Mocker.GetMock<IDiskProvider>()
                  .Setup(v => v.FileExists(path))
                  .Returns(true);
        }

        [Test]
        public void should_return_true_when_unmonitor_deleted_episdes_is_off()
        {
            GivenUnmonitorDeletedContents(false);

            Subject.IsSatisfiedBy(_parseResultSingle, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_when_searching()
        {
            Subject.IsSatisfiedBy(_parseResultSingle, new ReleaseDecisionInformation(false, new PortSearchCriteria())).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_file_exists()
        {
            WithExistingFile(_firstFile);

            Subject.IsSatisfiedBy(_parseResultSingle, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_false_if_file_is_missing()
        {
            Subject.IsSatisfiedBy(_parseResultSingle, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_true_if_both_of_multiple_content_exist()
        {
            WithExistingFile(_firstFile);
            WithExistingFile(_secondFile);

            Subject.IsSatisfiedBy(_parseResultMulti, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_false_if_one_of_multiple_content_is_missing()
        {
            WithExistingFile(_firstFile);

            Subject.IsSatisfiedBy(_parseResultMulti, new()).Accepted.Should().BeFalse();
        }

        // The games are not lost, their disk is unplugged. The user still chooses with the interactive search.
        [Test]
        public void should_download_nothing_again_when_the_disk_is_not_plugged_in([Values] bool isMissing, [Values] bool isUnmonitoring, [Values] bool isSearch)
        {
            GivenUnmonitorDeletedContents(isUnmonitoring);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.FolderExists(_folder)).Returns(!isMissing);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.FolderEmpty(_folder)).Returns(true);
            Mocker.GetMock<IMediaFileRepository>().Setup(s => s.GetFilesByPlatform(1)).Returns([_firstFile]);

            var information = new ReleaseDecisionInformation(false, isSearch ? new PortSearchCriteria() : null);
            var decision = Subject.IsSatisfiedBy(_parseResultSingle, information);

            decision.Accepted.Should().BeFalse();
            decision.Reason.Should().Be(DownloadRejectionReason.PlatformFolderUnusable);
            Subject.IsSatisfiedBy(_parseResultSingle, new ReleaseDecisionInformation(false, new PortSearchCriteria { InteractiveSearch = true })).Accepted.Should().BeTrue();
        }
    }
}
