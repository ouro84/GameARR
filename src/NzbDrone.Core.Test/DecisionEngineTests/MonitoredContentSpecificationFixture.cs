using System.Collections.Generic;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.DecisionEngine.Specifications.RssSync;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.DecisionEngineTests
{
    [TestFixture]

    public class MonitoredContentSpecificationFixture : CoreTest<MonitoredContentSpecification>
    {
        private MonitoredContentSpecification _monitoredContentSpecification;

        private RemoteContent _parseResultMulti;
        private RemoteContent _parseResultSingle;
        private Game _fakeGame;
        private Content _firstContent;
        private Content _secondContent;

        [SetUp]
        public void Setup()
        {
            _monitoredContentSpecification = Mocker.Resolve<MonitoredContentSpecification>();

            _fakeGame = Builder<Game>.CreateNew()
                .With(c => c.Monitored = true)
                .Build();

            _firstContent = new Content { Monitored = true };
            _secondContent = new Content { Monitored = true };

            var singleContentList = new List<Content> { _firstContent };
            var doubleContentList = new List<Content> { _firstContent, _secondContent };

            _parseResultMulti = new RemoteContent
            {
                Game = _fakeGame,
                Contents = doubleContentList
            };

            _parseResultSingle = new RemoteContent
            {
                Game = _fakeGame,
                Contents = singleContentList
            };
        }

        private void WithFirstContentUnmonitored()
        {
            _firstContent.Monitored = false;
        }

        private void WithSecondContentUnmonitored()
        {
            _secondContent.Monitored = false;
        }

        [Test]
        public void setup_should_return_monitored_content_should_return_true()
        {
            _monitoredContentSpecification.IsSatisfiedBy(_parseResultSingle, new()).Accepted.Should().BeTrue();
            _monitoredContentSpecification.IsSatisfiedBy(_parseResultMulti, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void not_monitored_game_should_be_skipped()
        {
            _fakeGame.Monitored = false;
            _monitoredContentSpecification.IsSatisfiedBy(_parseResultMulti, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void only_content_not_monitored_should_return_false()
        {
            WithFirstContentUnmonitored();
            _monitoredContentSpecification.IsSatisfiedBy(_parseResultSingle, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void both_contents_not_monitored_should_return_false()
        {
            WithFirstContentUnmonitored();
            WithSecondContentUnmonitored();
            _monitoredContentSpecification.IsSatisfiedBy(_parseResultMulti, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void only_first_content_not_monitored_should_return_false()
        {
            WithFirstContentUnmonitored();
            _monitoredContentSpecification.IsSatisfiedBy(_parseResultMulti, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void only_second_content_not_monitored_should_return_false()
        {
            WithSecondContentUnmonitored();
            _monitoredContentSpecification.IsSatisfiedBy(_parseResultMulti, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_true_for_single_content_search()
        {
            _fakeGame.Monitored = false;
            _monitoredContentSpecification.IsSatisfiedBy(_parseResultSingle, new ReleaseDecisionInformation(false, new SingleContentSearchCriteria())).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_content_is_monitored_for_port_search()
        {
            _monitoredContentSpecification.IsSatisfiedBy(_parseResultSingle, new ReleaseDecisionInformation(false, new PortSearchCriteria())).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_false_if_content_is_not_monitored_for_port_search()
        {
            WithFirstContentUnmonitored();
            _monitoredContentSpecification.IsSatisfiedBy(_parseResultSingle, new ReleaseDecisionInformation(false, new PortSearchCriteria { MonitoredContentsOnly = true })).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_true_if_content_is_not_monitored_and_monitoredContentsOnly_flag_is_false()
        {
            WithFirstContentUnmonitored();
            _monitoredContentSpecification.IsSatisfiedBy(_parseResultSingle, new ReleaseDecisionInformation(false, new SingleContentSearchCriteria { MonitoredContentsOnly = false })).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_false_if_content_is_not_monitored_and_monitoredContentsOnly_flag_is_true()
        {
            WithFirstContentUnmonitored();
            _monitoredContentSpecification.IsSatisfiedBy(_parseResultSingle, new ReleaseDecisionInformation(false, new SingleContentSearchCriteria { MonitoredContentsOnly = true })).Accepted.Should().BeFalse();
        }
    }
}
