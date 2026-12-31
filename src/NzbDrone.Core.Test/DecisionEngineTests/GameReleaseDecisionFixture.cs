using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Platforms;
using NzbDrone.Core.Profiles.Delay;
using NzbDrone.Core.Profiles.Preferences;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Profiles.Releases;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Queue;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.DecisionEngineTests
{
    // Runs every specification of the decision engine against releases a game indexer can return
    [TestFixture]
    public class GameReleaseDecisionFixture : CoreTest<DownloadDecisionMaker>
    {
        private Game _game;

        [SetUp]
        public void Setup()
        {
            _game = new Game
            {
                Id = 1,
                Title = "Celeste",
                Path = @"C:\Games\Celeste".AsOsAgnostic(),
                Monitored = true,
                Tags = new HashSet<int>(),
                QualityProfile = new QualityProfile
                {
                    Cutoff = Quality.Unknown.Id,
                    Items = Qualities.QualityFixture.GetDefaultQualities()
                }
            };

            var content = new Content { Id = 1, GameId = 1, Monitored = true };

            Mocker.GetMock<IParsingService>()
                  .Setup(c => c.Map(It.IsAny<ParsedContentInfo>(), It.IsAny<SearchCriteriaBase>()))
                  .Returns<ParsedContentInfo, SearchCriteriaBase>((parsed, _) => new RemoteContent
                  {
                      ParsedContentInfo = parsed,
                      Game = _game,
                      Platform = new Platform { Key = "ps2", PreferenceProfile = PreferenceProfile.CreateDefault(PlatformCatalog.GetByKey("ps2")) },
                      Contents = new List<Content> { content },
                      Languages = parsed.Criteria.Languages
                  });

            Mocker.GetMock<IDelayProfileService>()
                  .Setup(s => s.BestForTags(It.IsAny<HashSet<int>>()))
                  .Returns(new DelayProfile { EnableUsenet = true, EnableTorrent = true });

            Mocker.GetMock<IReleaseProfileService>()
                  .Setup(s => s.EnabledForTags(It.IsAny<HashSet<int>>(), It.IsAny<int>()))
                  .Returns(new List<ReleaseProfile>());

            Mocker.GetMock<IIndexerStatusService>()
                  .Setup(s => s.GetBlockedProviders())
                  .Returns(new List<IndexerStatus>());

            Mocker.GetMock<ICustomFormatCalculationService>()
                  .Setup(s => s.ParseCustomFormat(It.IsAny<RemoteContent>(), It.IsAny<long>()))
                  .Returns(new List<CustomFormat>());

            Mocker.GetMock<IQueueService>()
                  .Setup(s => s.GetQueue())
                  .Returns(new List<Queue.Queue>());

            Mocker.SetConstant<IUpgradableSpecification>(Mocker.Resolve<UpgradableSpecification>());

            var specifications = typeof(IDownloadDecisionEngineSpecification).Assembly
                .GetTypes()
                .Where(t => !t.IsAbstract && typeof(IDownloadDecisionEngineSpecification).IsAssignableFrom(t))
                .Select(Resolve)
                .ToList();

            Mocker.SetConstant<IEnumerable<IDownloadDecisionEngineSpecification>>(specifications);
        }

        private IDownloadDecisionEngineSpecification Resolve(Type type)
        {
            var resolve = Mocker.GetType().GetMethod(nameof(Mocker.Resolve)).MakeGenericMethod(type);

            return (IDownloadDecisionEngineSpecification)resolve.Invoke(Mocker, null);
        }

        private void AssertAccepted(string title, long size)
        {
            var release = new ReleaseInfo
            {
                Title = title,
                Size = size,
                DownloadProtocol = DownloadProtocol.Usenet,
                PublishDate = DateTime.UtcNow.AddDays(-1)
            };

            var decision = Subject.GetRssDecision(new List<ReleaseInfo> { release }).Single();

            string.Join("; ", decision.Rejections.Select(r => r.Message)).Should().BeEmpty();
        }

        [Test]
        public void should_accept_release_of_game_without_runtime()
        {
            AssertAccepted("[PS2] Resident Evil 4 [EU-MULTI]", 4.Gigabytes());
        }

        [Test]
        public void should_accept_disc_image()
        {
            AssertAccepted("[PS2] Shadow of the Colossus [EU-MULTI] DVD9 ISO", 8.Gigabytes());
        }

        [Test]
        public void should_accept_small_release_with_sample_in_title()
        {
            AssertAccepted("Celeste.NSW-SAMPLE", 40.Megabytes());
        }
    }
}
