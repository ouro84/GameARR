using System.Data.Common;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.TvTests.GameRepositoryTests
{
    [TestFixture]

    public class GameRepositoryFixture : DbTest<GameRepository, Game>
    {
        [Test]
        public void should_lazyload_quality_profile()
        {
            var profile = new QualityProfile
                {
                    Items = Qualities.QualityFixture.GetDefaultQualities(Quality.Bluray1080p, Quality.DVD, Quality.HDTV720p),

                    Cutoff = Quality.Bluray1080p.Id,
                    Name = "TestProfile"
                };

            Mocker.Resolve<QualityProfileRepository>().Insert(profile);

            var game = Builder<Game>.CreateNew().BuildNew();
            game.QualityProfileId = profile.Id;

            Subject.Insert(game);

            StoredModel.QualityProfile.Should().NotBeNull();
        }

        [Test]
        public void should_find_all_games_with_an_ambiguous_title()
        {
            var games = Builder<Game>.CreateListOfSize(2)
                .All()
                .With(a => a.Id = 0)
                .With(a => a.CleanTitle = "breakingbad")
                .With(a => a.Year = 2008)
                .BuildList();

            Subject.InsertMany(games);

            Subject.FindAllByTitle("breakingbad").Should().HaveCount(2);
            Subject.FindAllByTitle("breakingbad", 2008).Should().HaveCount(2);
        }

        [Test]
        public void should_find_a_game_by_igdb_id()
        {
            var games = Builder<Game>.CreateListOfSize(2).All().With(a => a.Id = 0).BuildList();
            Subject.InsertMany(games);

            Subject.FindByIgdbId(games[1].IgdbId).Id.Should().Be(games[1].Id);
            Subject.FindByIgdbId(1802).Should().BeNull();
            Subject.AllGameIgdbIds().Should().BeEquivalentTo(games.ToDictionary(g => g.Id, g => g.IgdbId));
        }

        [Test]
        public void should_refuse_two_games_with_the_same_igdb_id()
        {
            var games = Builder<Game>.CreateListOfSize(2).All().With(a => a.Id = 0).With(a => a.IgdbId = 1802).BuildList();

            Subject.Invoking(s => s.InsertMany(games)).Should().Throw<DbException>().WithMessage("*IgdbId*");
        }
    }
}
