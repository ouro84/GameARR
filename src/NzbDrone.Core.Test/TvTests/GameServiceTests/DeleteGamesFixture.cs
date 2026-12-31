using System.Collections.Generic;
using System.IO;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.RootFolders;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Core.Tv.Events;

namespace NzbDrone.Core.Test.TvTests.GameServiceTests
{
    // With the real tables: the event is all that is left of a deleted Game
    [TestFixture]
    public class DeleteGamesFixture : DbTest
    {
        private List<Game> _games;
        private string _folder;
        private GameDeletedEvent _event;

        [SetUp]
        public void Setup()
        {
            UseRealDisk();

            _games = Builder<Game>.CreateListOfSize(3)
                .All()
                .With(g => g.Id = 0)
                .BuildListOfNew()
                .ToList();
            _folder = Path.Combine(TempFolder, "pc");
            GivenPlatformFolders(_folder);
            Directory.CreateDirectory(_folder);
            Db.InsertMany(_games);

            foreach (var game in _games)
            {
                File.WriteAllText(Path.Combine(_folder, GetName(game)), "game");
                Db.Insert(new ContentFile { GameId = game.Id, PlatformId = 1, RelativePath = GetName(game), Languages = [Language.English] });
            }

            Mocker.SetConstant<IGameRepository>(Mocker.Resolve<GameRepository>());
            Mocker.SetConstant<IMediaFileRepository>(Mocker.Resolve<MediaFileRepository>());
            Mocker.SetConstant<IMediaFileService>(Mocker.Resolve<MediaFileService>());
            Mocker.SetConstant<IGameService>(Mocker.Resolve<GameService>());

            Mocker.GetMock<IRootFolderService>().Setup(s => s.All()).Returns([]);
            Mocker.GetMock<IEventAggregator>()
                  .Setup(s => s.PublishEvent(It.IsAny<GameDeletedEvent>()))
                  .Callback<GameDeletedEvent>(e => _event = e);
        }

        private static string GetName(Game game)
        {
            return $"{game.Title}.iso";
        }

        private void DeleteTheFirstTwoGames()
        {
            Mocker.Resolve<IGameService>().DeleteGames(_games.Take(2).Select(g => g.Id).ToList(), true, false);
        }

        [Test]
        public void should_give_the_files_of_the_games_to_the_subscribers()
        {
            DeleteTheFirstTwoGames();

            Mocker.Resolve<IGameRepository>().All().Should().ContainSingle();
            _event.ContentFiles.Select(f => f.GameId).Should().BeEquivalentTo(_games.Take(2).Select(g => g.Id));
            _event.ContentFiles.Should().OnlyContain(f => f.Game.Value.Id == f.GameId && f.RelativePath == GetName(f.Game.Value));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void should_delete_the_files_whichever_subscriber_comes_first(bool areRowsDeleted)
        {
            Mocker.GetMock<IConfigService>().SetupGet(s => s.RecycleBin).Returns("");
            Mocker.SetConstant<IDiskElementTransferService>(Mocker.Resolve<DiskElementTransferService>());
            Mocker.SetConstant<IRecycleBinProvider>(Mocker.Resolve<RecycleBinProvider>());
            Mocker.SetConstant<IDiskElementService>(Mocker.Resolve<DiskElementService>());

            DeleteTheFirstTwoGames();

            if (areRowsDeleted)
            {
                Mocker.Resolve<MediaFileService>().HandleAsync(_event);
                Mocker.Resolve<IMediaFileRepository>().All().Should().ContainSingle();
            }

            Mocker.Resolve<Core.MediaFiles.MediaFileDeletionService>().HandleAsync(_event);

            Directory.GetFiles(_folder, "*", SearchOption.AllDirectories).Should().Equal(Path.Combine(_folder, GetName(_games.Last())));
        }
    }
}
