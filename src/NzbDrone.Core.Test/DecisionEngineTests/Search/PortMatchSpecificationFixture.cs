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
    public class PortMatchSpecificationFixture : TestBase<PortMatchSpecification>
    {
        private readonly RemoteContent _remoteContent = new() { Contents = [new Content { PlatformId = 5 }] };

        private DownloadSpecDecision Search(SearchCriteriaBase searchCriteria)
        {
            return Subject.IsSatisfiedBy(_remoteContent, new ReleaseDecisionInformation(false, searchCriteria));
        }

        [Test]
        public void should_accept_a_release_of_the_searched_port()
        {
            Search(new PortSearchCriteria { PlatformId = 5 }).Accepted.Should().BeTrue();
            Search(new SingleContentSearchCriteria { PlatformId = 5 }).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_reject_a_release_of_another_port()
        {
            Search(new PortSearchCriteria { PlatformId = 10 }).Reason.Should().Be(DownloadRejectionReason.WrongPort);
            Search(new SingleContentSearchCriteria { PlatformId = 10 }).Reason.Should().Be(DownloadRejectionReason.WrongPort);
        }

        [Test]
        public void should_accept_any_port_without_a_search()
        {
            Search(null).Accepted.Should().BeTrue();
        }
    }
}
