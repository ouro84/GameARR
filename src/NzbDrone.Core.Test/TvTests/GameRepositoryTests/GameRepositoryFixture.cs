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

        private void GivenGame()
        {
            var games = Builder<Game>.CreateListOfSize(2)
                .All()
                .With(a => a.Id = 0)
                .TheFirst(1)
                .With(x => x.CleanTitle = "crown")
                .TheNext(1)
                .With(x => x.CleanTitle = "crownextralong")
                .BuildList();

            Subject.InsertMany(games);
        }

        [TestCase("crow")]
        [TestCase("rownc")]
        public void should_find_no_inexact_matches(string cleanTitle)
        {
            GivenGame();

            var found = Subject.FindByTitleInexact(cleanTitle);
            found.Should().BeEmpty();
        }

        [TestCase("crowna")]
        [TestCase("acrown")]
        [TestCase("acrowna")]
        public void should_find_one_inexact_match(string cleanTitle)
        {
            GivenGame();

            var found = Subject.FindByTitleInexact(cleanTitle);
            found.Should().HaveCount(1);
            found.First().CleanTitle.Should().Be("crown");
        }

        [TestCase("crownextralong")]
        [TestCase("crownextralonga")]
        [TestCase("acrownextralong")]
        [TestCase("acrownextralonga")]
        public void should_find_two_inexact_matches(string cleanTitle)
        {
            GivenGame();

            var found = Subject.FindByTitleInexact(cleanTitle);
            found.Should().HaveCount(2);
            found.Select(x => x.CleanTitle).Should().BeEquivalentTo(new[] { "crown", "crownextralong" });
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
    }
}
