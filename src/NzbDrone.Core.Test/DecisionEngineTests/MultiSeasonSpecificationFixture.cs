using System;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.DecisionEngineTests
{
    [TestFixture]
    public class MultiSeasonSpecificationFixture : CoreTest<MultiSeasonSpecification>
    {
        private RemoteContent _remoteContent;

        [SetUp]
        public void Setup()
        {
            var series = Builder<Game>.CreateNew().With(s => s.Id = 1234).Build();
            _remoteContent = new RemoteContent
            {
                ParsedContentInfo = new ParsedContentInfo
                {
                    FullPort = true,
                    PlatformIds = [1, 2, 3, 4, 5]
                },
                Contents = Builder<Content>.CreateListOfSize(3)
                                           .All()
                                           .With(s => s.GameId = series.Id)
                                           .BuildList(),
                Game = series,
                Release = new ReleaseInfo
                {
                    Title = "Series.Title.S01-05.720p.BluRay.X264-RlsGrp"
                }
            };
        }

        [Test]
        public void should_return_true_if_is_not_a_multi_season_release()
        {
            _remoteContent.ParsedContentInfo.PlatformIds = [1];
            _remoteContent.Contents.Last().ReleaseDate = DateTime.UtcNow.AddDays(+2);
            Subject.IsSatisfiedBy(_remoteContent, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_false_if_is_a_multi_season_release()
        {
            var decision = Subject.IsSatisfiedBy(_remoteContent, new());

            decision.Accepted.Should().BeFalse();
            decision.Reason.Should().Be(DownloadRejectionReason.MultiSeason);
        }

        [Test]
        public void should_return_false_if_is_a_multi_season_release_in_interactive_search()
        {
            var information = new ReleaseDecisionInformation(false, new SeasonSearchCriteria { SeasonNumber = 3, InteractiveSearch = true });

            Subject.IsSatisfiedBy(_remoteContent, information).Accepted.Should().BeFalse();
        }
    }
}
