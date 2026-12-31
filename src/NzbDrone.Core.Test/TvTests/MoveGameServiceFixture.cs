using System.Collections.Generic;
using System.IO;
using System.Linq;
using FizzWare.NBuilder;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Core.Tv.Commands;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.TvTests
{
    [TestFixture]
    public class MoveGameServiceFixture : CoreTest<MoveGameService>
    {
        private Game _game;
        private MoveGameCommand _command;
        private BulkMoveGameCommand _bulkCommand;

        [SetUp]
        public void Setup()
        {
            _game = Builder<Game>
                .CreateNew()
                .Build();

            _command = new MoveGameCommand
                       {
                           GameId = 1,
                           SourcePath = @"C:\Test\TV\Game".AsOsAgnostic(),
                           DestinationPath = @"C:\Test\TV2\Game".AsOsAgnostic()
                       };

            _bulkCommand = new BulkMoveGameCommand
                       {
                           Games = new List<BulkMoveGame>
                                    {
                                        new BulkMoveGame
                                        {
                                            GameId = 1,
                                            SourcePath = @"C:\Test\TV\Game".AsOsAgnostic()
                                        }
                                    },
                           DestinationRootFolder = @"C:\Test\TV2".AsOsAgnostic()
                       };

            Mocker.GetMock<IGameService>()
                  .Setup(s => s.GetGame(It.IsAny<int>()))
                  .Returns(_game);

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FolderExists(It.IsAny<string>()))
                  .Returns(true);
        }

        private void GivenFailedMove()
        {
            Mocker.GetMock<IDiskElementTransferService>()
                  .Setup(s => s.Transfer(It.IsAny<string>(), It.IsAny<string>(), TransferMode.Move, null))
                  .Throws<IOException>();
        }

        [Test]
        public void should_log_error_when_move_throws_an_exception()
        {
            GivenFailedMove();

            Subject.Execute(_command);

            ExceptionVerification.ExpectedErrors(1);
        }

        [Test]
        public void should_revert_game_path_on_error()
        {
            GivenFailedMove();

            Subject.Execute(_command);

            ExceptionVerification.ExpectedErrors(1);

            Mocker.GetMock<IGameService>()
                  .Verify(v => v.UpdateGame(It.IsAny<Game>(), It.IsAny<bool>(), It.IsAny<bool>()), Times.Once());
        }

        [Test]
        public void should_update_game_path_after_successful_move()
        {
            Subject.Execute(_command);

            Mocker.GetMock<IDiskElementTransferService>()
                  .Verify(v => v.Transfer(_command.SourcePath, _command.DestinationPath, TransferMode.Move, null), Times.Once());

            Mocker.GetMock<IGameService>()
                  .Verify(v => v.UpdateGame(It.Is<Game>(s => s.Path == _command.DestinationPath), It.IsAny<bool>(), It.IsAny<bool>()), Times.Once());
        }

        [Test]
        public void should_use_destination_path()
        {
            Subject.Execute(_command);

            Mocker.GetMock<IDiskElementTransferService>()
                  .Verify(v => v.Transfer(_command.SourcePath, _command.DestinationPath, TransferMode.Move, null), Times.Once());

            Mocker.GetMock<IBuildFileNames>()
                  .Verify(v => v.GetGameFolder(It.IsAny<Game>(), null), Times.Never());
        }

        [Test]
        public void should_build_new_path_when_root_folder_is_provided()
        {
            var gameFolder = "Game";
            var expectedPath = Path.Combine(_bulkCommand.DestinationRootFolder, gameFolder);

            Mocker.GetMock<IBuildFileNames>()
                    .Setup(s => s.GetGameFolder(It.IsAny<Game>(), null))
                    .Returns(gameFolder);

            Subject.Execute(_bulkCommand);

            Mocker.GetMock<IDiskElementTransferService>()
                  .Verify(v => v.Transfer(_bulkCommand.Games.First().SourcePath, expectedPath, TransferMode.Move, null), Times.Once());
        }

        [Test]
        public void should_skip_game_folder_if_it_does_not_exist_and_update_path_when_destination_exists()
        {
            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FolderExists(_command.SourcePath))
                  .Returns(false);

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FolderExists(_command.DestinationPath))
                  .Returns(true);

            Subject.Execute(_command);

            Mocker.GetMock<IDiskElementTransferService>()
                  .Verify(v => v.Transfer(_command.SourcePath, _command.DestinationPath, TransferMode.Move, null), Times.Never());

            Mocker.GetMock<IBuildFileNames>()
                  .Verify(v => v.GetGameFolder(It.IsAny<Game>(), null), Times.Never());

            Mocker.GetMock<IGameService>()
                  .Verify(v => v.UpdateGame(It.Is<Game>(s => s.Path == _command.DestinationPath), It.IsAny<bool>(), It.IsAny<bool>()), Times.Once());
        }

        [Test]
        public void should_update_path_to_destination_if_neither_source_nor_destination_folder_exists()
        {
            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FolderExists(It.IsAny<string>()))
                  .Returns(false);

            Subject.Execute(_command);

            ExceptionVerification.ExpectedWarns(1);

            Mocker.GetMock<IDiskElementTransferService>()
                  .Verify(v => v.Transfer(_command.SourcePath, _command.DestinationPath, TransferMode.Move, null), Times.Never());

            Mocker.GetMock<IGameService>()
                  .Verify(v => v.UpdateGame(It.Is<Game>(s => s.Path == _command.DestinationPath && s.PendingPath == null), It.IsAny<bool>(), It.IsAny<bool>()), Times.Once());
        }

        [Test]
        public void should_update_path_to_destination_when_source_path_is_invalid()
        {
            _command.SourcePath = string.Empty;

            Subject.Execute(_command);

            ExceptionVerification.ExpectedWarns(1);

            Mocker.GetMock<IGameService>()
                  .Verify(v => v.UpdateGame(It.Is<Game>(s => s.Path == _command.DestinationPath), It.IsAny<bool>(), It.IsAny<bool>()), Times.Once());
        }

        [Test]
        public void should_clear_pending_path_after_successful_move()
        {
            _game.PendingPath = _command.DestinationPath;

            Subject.Execute(_command);

            Mocker.GetMock<IGameService>()
                  .Verify(v => v.UpdateGame(It.Is<Game>(s => s.PendingPath == null), It.IsAny<bool>(), It.IsAny<bool>()), Times.Once());
        }

        [Test]
        public void should_clear_pending_path_after_failed_move()
        {
            GivenFailedMove();
            _game.PendingPath = _command.DestinationPath;

            Subject.Execute(_command);

            ExceptionVerification.ExpectedErrors(1);

            Mocker.GetMock<IGameService>()
                  .Verify(v => v.UpdateGame(It.Is<Game>(s => s.PendingPath == null), It.IsAny<bool>(), It.IsAny<bool>()), Times.Once());
        }

        [Test]
        public void should_clear_pending_path_when_already_at_destination()
        {
            _game.PendingPath = _command.DestinationPath;

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FolderExists(It.IsAny<string>()))
                  .Returns(true);

            Subject.Execute(new MoveGameCommand
            {
                GameId = 1,
                SourcePath = _command.SourcePath,
                DestinationPath = _command.SourcePath
            });

            Mocker.GetMock<IGameService>()
                  .Verify(v => v.UpdateGame(It.Is<Game>(s => s.PendingPath == null), It.IsAny<bool>(), It.IsAny<bool>()), Times.Once());
        }
    }
}
