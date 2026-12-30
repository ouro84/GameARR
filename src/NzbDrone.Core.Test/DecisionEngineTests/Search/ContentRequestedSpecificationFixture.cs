using System.Collections.Generic;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.DecisionEngine.Specifications.Search;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Platforms;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.DecisionEngineTests.Search
{
    [TestFixture]
    public class ContentRequestedSpecificationFixture : CoreTest<ContentRequestedSpecification>
    {
        private ReleaseDecisionInformation _information;

        [SetUp]
        public void Setup()
        {
            var searchCriteria = new SingleContentSearchCriteria { Contents = new List<Content> { new Content { Id = 1 } } };

            _information = new ReleaseDecisionInformation(false, searchCriteria);
        }

        [Test]
        public void should_accept_requested_content()
        {
            var remoteContent = new RemoteContent { Contents = new List<Content> { new Content { Id = 1 } } };

            Subject.IsSatisfiedBy(remoteContent, _information).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_name_the_platform_of_a_content_that_was_not_requested()
        {
            var remoteContent = new RemoteContent
            {
                ParsedContentInfo = new ParsedContentInfo(),
                Platform = new Platform { Name = "PlayStation 2" },
                Contents = new List<Content> { new Content { Id = 2, PlatformId = 8, ContentNumber = 1 } }
            };

            var decision = Subject.IsSatisfiedBy(remoteContent, _information);

            decision.Reason.Should().Be(DownloadRejectionReason.WrongContent);
            decision.Message.Should().Be("Not requested: release is for PlayStation 2");
        }
    }
}
