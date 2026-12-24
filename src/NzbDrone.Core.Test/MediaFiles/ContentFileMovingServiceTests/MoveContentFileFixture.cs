using System;
using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.RootFolders;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.ContentFileMovingServiceTests
{
    [TestFixture]
    public class MoveContentFileFixture : CoreTest<ContentFileMovingService>
    {
        private Game _game;
        private ContentFile _contentFile;
        private LocalContent _localContent;

        [SetUp]
        public void Setup()
        {
            _game = Builder<Game>.CreateNew()
                                     .With(s => s.Path = @"C:\Test\TV\Game".AsOsAgnostic())
                                     .Build();

            _contentFile = Builder<ContentFile>.CreateNew()
                                               .With(f => f.Path = null)
                                               .With(f => f.RelativePath = @"Port 1\File.avi")
                                               .Build();

            _localContent = Builder<LocalContent>.CreateNew()
                                                 .With(l => l.Game = _game)
                                                 .With(l => l.Contents = Builder<Content>.CreateListOfSize(1).Build().ToList())
                                                 .Build();

            Mocker.GetMock<IBuildFileNames>()
                  .Setup(s => s.BuildFilePath(It.IsAny<List<Content>>(), It.IsAny<Game>(), It.IsAny<ContentFile>(), It.IsAny<string>(), It.IsAny<NamingConfig>(), It.IsAny<List<CustomFormat>>()))
                  .Returns(@"C:\Test\TV\Game\Port 01\File Name.avi".AsOsAgnostic());

            Mocker.GetMock<IBuildFileNames>()
                  .Setup(s => s.BuildSeasonPath(It.IsAny<Game>(), It.IsAny<int>()))
                  .Returns(@"C:\Test\TV\Game\Port 01".AsOsAgnostic());

            var rootFolder = @"C:\Test\TV\".AsOsAgnostic();

            Mocker.GetMock<IRootFolderService>()
                .Setup(s => s.GetBestRootFolderPath(It.IsAny<string>()))
                .Returns(rootFolder);

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FolderExists(rootFolder))
                  .Returns(true);

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FileExists(It.IsAny<string>()))
                  .Returns(true);
        }

        [Test]
        public void should_catch_UnauthorizedAccessException_during_folder_inheritance()
        {
            WindowsOnly();

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.InheritFolderPermissions(It.IsAny<string>()))
                  .Throws<UnauthorizedAccessException>();

            Subject.MoveContentFile(_contentFile, _localContent);
        }

        [Test]
        public void should_catch_InvalidOperationException_during_folder_inheritance()
        {
            WindowsOnly();

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.InheritFolderPermissions(It.IsAny<string>()))
                  .Throws<InvalidOperationException>();

            Subject.MoveContentFile(_contentFile, _localContent);
        }

        [Test]
        public void should_notify_on_game_folder_creation()
        {
            Subject.MoveContentFile(_contentFile, _localContent);

            Mocker.GetMock<IEventAggregator>()
                  .Verify(s => s.PublishEvent<ContentFolderCreatedEvent>(It.Is<ContentFolderCreatedEvent>(p =>
                      p.GameFolder.IsNotNullOrWhiteSpace())),
                      Times.Once());
        }

        [Test]
        public void should_notify_on_port_folder_creation()
        {
            Subject.MoveContentFile(_contentFile, _localContent);

            Mocker.GetMock<IEventAggregator>()
                  .Verify(s => s.PublishEvent<ContentFolderCreatedEvent>(It.Is<ContentFolderCreatedEvent>(p =>
                      p.PortFolder.IsNotNullOrWhiteSpace())),
                      Times.Once());
        }

        [Test]
        public void should_not_notify_if_game_folder_already_exists()
        {
            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FolderExists(_game.Path))
                  .Returns(true);

            Subject.MoveContentFile(_contentFile, _localContent);

            Mocker.GetMock<IEventAggregator>()
                  .Verify(s => s.PublishEvent<ContentFolderCreatedEvent>(It.Is<ContentFolderCreatedEvent>(p =>
                      p.GameFolder.IsNotNullOrWhiteSpace())),
                      Times.Never());
        }
    }
}
