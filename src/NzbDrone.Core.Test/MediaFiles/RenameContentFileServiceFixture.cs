using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.Commands;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles
{
    public class RenameContentFileServiceFixture : CoreTest<RenameContentFileService>
    {
        private Game _game;
        private List<ContentFile> _contentFiles;

        [SetUp]
        public void Setup()
        {
            _game = Builder<Game>.CreateNew()
                                     .Build();

            GivenPlatformFolders(@"C:\Games\pc".AsOsAgnostic());

            _contentFiles = Builder<ContentFile>.CreateListOfSize(2)
                                                .All()
                                                .With(e => e.GameId = _game.Id)
                                                .With(e => e.PlatformId = 1)
                                                .Build()
                                                .ToList();

            Mocker.GetMock<IGameService>()
                  .Setup(s => s.GetGame(_game.Id))
                  .Returns(_game);
        }

        private void GivenNoContentFiles()
        {
            Mocker.GetMock<IMediaFileService>()
                  .Setup(s => s.Get(It.IsAny<IEnumerable<int>>()))
                  .Returns(new List<ContentFile>());
        }

        private void GivenContentFiles()
        {
            Mocker.GetMock<IMediaFileService>()
                  .Setup(s => s.Get(It.IsAny<IEnumerable<int>>()))
                  .Returns(_contentFiles);
        }

        private void GivenMovedFiles()
        {
            Mocker.GetMock<IMoveContentFiles>()
                  .Setup(s => s.MoveContentFile(It.IsAny<ContentFile>(), _game));
        }

        [Test]
        public void should_not_publish_event_if_no_files_to_rename()
        {
            GivenNoContentFiles();

            Subject.Execute(new RenameFilesCommand(_game.Id, new List<int> { 1 }));

            Mocker.GetMock<IEventAggregator>()
                  .Verify(v => v.PublishEvent(It.IsAny<GameRenamedEvent>()), Times.Never());
        }

        [Test]
        public void should_not_publish_event_if_no_files_are_renamed()
        {
            GivenContentFiles();

            Mocker.GetMock<IMoveContentFiles>()
                  .Setup(s => s.MoveContentFile(It.IsAny<ContentFile>(), It.IsAny<Game>()))
                  .Throws(new SameFilenameException("Same file name", "Filename"));

            Subject.Execute(new RenameFilesCommand(_game.Id, new List<int> { 1 }));

            Mocker.GetMock<IEventAggregator>()
                  .Verify(v => v.PublishEvent(It.IsAny<GameRenamedEvent>()), Times.Never());
        }

        [Test]
        public void should_publish_event_if_files_are_renamed()
        {
            GivenContentFiles();
            GivenMovedFiles();

            Subject.Execute(new RenameFilesCommand(_game.Id, new List<int> { 1 }));

            Mocker.GetMock<IEventAggregator>()
                  .Verify(v => v.PublishEvent(It.IsAny<GameRenamedEvent>()), Times.Once());
        }

        [Test]
        public void should_update_moved_files()
        {
            GivenContentFiles();
            GivenMovedFiles();

            Subject.Execute(new RenameFilesCommand(_game.Id, new List<int> { 1 }));

            Mocker.GetMock<IMediaFileService>()
                  .Verify(v => v.Update(It.IsAny<ContentFile>()), Times.Exactly(2));
        }

        [Test]
        public void should_get_contentfiles_by_ids_only()
        {
            GivenContentFiles();
            GivenMovedFiles();

            var files = new List<int> { 1 };

            Subject.Execute(new RenameFilesCommand(_game.Id, files));

            Mocker.GetMock<IMediaFileService>()
                  .Verify(v => v.Get(files), Times.Once());
        }
    }
}
