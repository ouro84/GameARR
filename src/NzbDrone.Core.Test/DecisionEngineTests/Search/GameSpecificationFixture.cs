using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.DecisionEngine.Specifications.Search;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.DecisionEngineTests.Search
{
    [TestFixture]
    public class GameSpecificationFixture : TestBase<GameSpecification>
    {
        private Game _game1;
        private Game _game2;
        private RemoteContent _remoteContent = new();
        private SearchCriteriaBase _searchCriteria = new SingleContentSearchCriteria();
        private ReleaseDecisionInformation _information;

        [SetUp]
        public void Setup()
        {
            _game1 = Builder<Game>.CreateNew().With(s => s.Id = 1).Build();
            _game2 = Builder<Game>.CreateNew().With(s => s.Id = 2).Build();

            _remoteContent.Game = _game1;
            _information = new ReleaseDecisionInformation(false, _searchCriteria);
        }

        [Test]
        public void should_return_false_if_game_doesnt_match()
        {
            _searchCriteria.Game = _game2;

            Subject.IsSatisfiedBy(_remoteContent, _information).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_true_when_game_ids_match()
        {
            _searchCriteria.Game = _game1;

            Subject.IsSatisfiedBy(_remoteContent, _information).Accepted.Should().BeTrue();
        }
    }
}
