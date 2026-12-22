using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.HealthCheck.Checks;
using NzbDrone.Core.Localization;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.HealthCheck.Checks
{
    [TestFixture]
    public class RemovedGameCheckFixture : CoreTest<RemovedGameCheck>
    {
        private void GivenGames(int amount, int deleted)
        {
            List<Game> games;

            if (amount == 0)
            {
                games = new List<Game>();
            }
            else if (deleted == 0)
            {
                games = Builder<Game>.CreateListOfSize(amount)
                    .All()
                    .With(v => v.Status = GameStatusType.Continuing)
                    .BuildList();
            }
            else
            {
                games = Builder<Game>.CreateListOfSize(amount)
                    .All()
                    .With(v => v.Status = GameStatusType.Continuing)
                    .Random(deleted)
                    .With(v => v.Status = GameStatusType.Deleted)
                    .BuildList();
            }

            Mocker.GetMock<IGameService>()
                .Setup(v => v.GetGamesByStatus(GameStatusType.Deleted))
                .Returns(games.Where(v => v.Status == GameStatusType.Deleted).ToList());

            Mocker.GetMock<ILocalizationService>()
                .Setup(s => s.GetLocalizedString(It.IsAny<string>()))
                .Returns("Some Warning Message");
        }

        [Test]
        public void should_return_error_if_game_no_longer_on_tvdb()
        {
            GivenGames(4, 1);

            Subject.Check().ShouldBeError();
        }

        [Test]
        public void should_return_error_if_multiple_games_no_longer_on_tvdb()
        {
            GivenGames(4, 2);

            Subject.Check().ShouldBeError();
        }

        [Test]
        public void should_return_ok_if_all_games_still_on_tvdb()
        {
            GivenGames(4, 0);

            Subject.Check().ShouldBeOk();
        }

        [Test]
        public void should_return_ok_if_no_games_exist()
        {
            GivenGames(0, 0);

            Subject.Check().ShouldBeOk();
        }
    }
}
