using System;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.DecisionEngine.Specifications.Search;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.DecisionEngineTests.Search.SingleEpisodeSearchMatchSpecificationTests
{
    [TestFixture]
    public class StandardEpisodeSearch : TestBase<SingleEpisodeSearchMatchSpecification>
    {
        private readonly RemoteContent _remoteContent = new();
        private readonly SingleEpisodeSearchCriteria _searchCriteria = new();
        private ReleaseDecisionInformation _information;

        [SetUp]
        public void Setup()
        {
            _remoteContent.ParsedContentInfo = new ParsedContentInfo
            {
                PlatformIds = [5],
                ContentNumbers = [1]
            };

            _searchCriteria.SeasonNumber = 5;
            _searchCriteria.EpisodeNumber = 1;
            _information = new ReleaseDecisionInformation(false, _searchCriteria);
        }

        [Test]
        public void should_return_false_if_season_does_not_match()
        {
            _remoteContent.ParsedContentInfo.PlatformIds = [10];

            Subject.IsSatisfiedBy(_remoteContent, _information).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_false_if_full_season_result_for_single_episode_search()
        {
            _remoteContent.ParsedContentInfo.ContentNumbers = Array.Empty<int>();

            Subject.IsSatisfiedBy(_remoteContent, _information).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_false_if_episode_number_does_not_match_search_criteria()
        {
            _remoteContent.ParsedContentInfo.ContentNumbers = [2];

            Subject.IsSatisfiedBy(_remoteContent, _information).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_true_if_full_season_result_for_full_season_search()
        {
            Subject.IsSatisfiedBy(_remoteContent, _information).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_reject_as_full_season_if_searched_season_is_within_multi_season_pack_range()
        {
            _remoteContent.ParsedContentInfo.PlatformIds = [1, 2, 3, 4, 5];
            _remoteContent.ParsedContentInfo.ContentNumbers = [];
            _remoteContent.ParsedContentInfo.FullPort = true;
            _searchCriteria.SeasonNumber = 3;

            var decision = Subject.IsSatisfiedBy(_remoteContent, _information);

            decision.Accepted.Should().BeFalse();
            decision.Reason.Should().Be(DownloadRejectionReason.FullSeason);
        }

        [Test]
        public void should_reject_as_wrong_season_if_searched_season_is_outside_multi_season_pack_range()
        {
            _remoteContent.ParsedContentInfo.PlatformIds = [1, 2, 3, 4, 5];
            _remoteContent.ParsedContentInfo.ContentNumbers = [];
            _remoteContent.ParsedContentInfo.FullPort = true;
            _searchCriteria.SeasonNumber = 7;

            var decision = Subject.IsSatisfiedBy(_remoteContent, _information);

            decision.Accepted.Should().BeFalse();
            decision.Reason.Should().Be(DownloadRejectionReason.WrongSeason);
        }
    }
}
