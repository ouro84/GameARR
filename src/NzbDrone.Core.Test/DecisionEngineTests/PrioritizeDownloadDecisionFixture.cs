using System;
using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Platforms;
using NzbDrone.Core.Profiles.Delay;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Test.Profiles.Preferences;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.DecisionEngineTests
{
    [TestFixture]
    public class PrioritizeDownloadDecisionFixture : CoreTest<DownloadDecisionPriorizationService>
    {
        private Game _game;
        private Platform _platform;

        [SetUp]
        public void Setup()
        {
            GivenPreferredDownloadProtocol(DownloadProtocol.Usenet);

            _game = Builder<Game>.CreateNew().Build();
            _platform = PreferenceProfileTestHelpers.GetPlatform();
        }

        private Content GivenContent(int id)
        {
            return Builder<Content>.CreateNew()
                            .With(e => e.Id = id)
                            .With(e => e.ContentNumber = id)
                            .Build();
        }

        private RemoteContent GivenRemoteContent(List<Content> contents, Language language, int age = 0, long size = 0, DownloadProtocol downloadProtocol = DownloadProtocol.Usenet, int indexerPriority = 25)
        {
            var remoteContent = new RemoteContent();
            remoteContent.ParsedContentInfo = new ParsedContentInfo();
            remoteContent.ParsedContentInfo.Criteria.Languages = new List<Language> { language };

            remoteContent.Contents = new List<Content>();
            remoteContent.Contents.AddRange(contents);

            remoteContent.Release = new ReleaseInfo();
            remoteContent.Release.PublishDate = DateTime.Now.AddDays(-age);
            remoteContent.Release.Size = size;
            remoteContent.Release.DownloadProtocol = downloadProtocol;
            remoteContent.Release.IndexerPriority = indexerPriority;

            remoteContent.Game = _game;
            remoteContent.Platform = _platform;

            return remoteContent;
        }

        private void GivenPreferredDownloadProtocol(DownloadProtocol downloadProtocol)
        {
            Mocker.GetMock<IDelayProfileService>()
                  .Setup(s => s.BestForTags(It.IsAny<HashSet<int>>()))
                  .Returns(new DelayProfile
                  {
                      PreferredProtocol = downloadProtocol
                  });
        }

        [Test]
        public void should_order_by_age_then_largest_rounded_to_200mb()
        {
            var remoteContentSd = GivenRemoteContent(new List<Content> { GivenContent(1) }, Language.Spanish, size: 100.Megabytes(), age: 1);
            var remoteContentHdSmallOld = GivenRemoteContent(new List<Content> { GivenContent(1) }, Language.English, size: 1200.Megabytes(), age: 1000);
            var remoteContentSmallYoung = GivenRemoteContent(new List<Content> { GivenContent(1) }, Language.English, size: 1250.Megabytes(), age: 10);
            var remoteContentHdLargeYoung = GivenRemoteContent(new List<Content> { GivenContent(1) }, Language.English, size: 3000.Megabytes(), age: 1);

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteContentSd));
            decisions.Add(new DownloadDecision(remoteContentHdSmallOld));
            decisions.Add(new DownloadDecision(remoteContentSmallYoung));
            decisions.Add(new DownloadDecision(remoteContentHdLargeYoung));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            qualifiedReports.First().RemoteContent.Should().Be(remoteContentHdLargeYoung);
        }

        [Test]
        public void should_order_by_youngest()
        {
            var remoteContent1 = GivenRemoteContent(new List<Content> { GivenContent(1) }, Language.English, age: 10);
            var remoteContent2 = GivenRemoteContent(new List<Content> { GivenContent(1) }, Language.English, age: 5);

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteContent1));
            decisions.Add(new DownloadDecision(remoteContent2));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            qualifiedReports.First().RemoteContent.Should().Be(remoteContent2);
        }

        [Test]
        public void should_not_throw_if_no_contents_are_found()
        {
            var remoteContent1 = GivenRemoteContent(new List<Content> { GivenContent(1) }, Language.English, size: 500.Megabytes());
            var remoteContent2 = GivenRemoteContent(new List<Content> { GivenContent(1) }, Language.English, size: 500.Megabytes());

            remoteContent1.Contents = new List<Content>();

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteContent1));
            decisions.Add(new DownloadDecision(remoteContent2));

            Subject.PrioritizeDecisions(decisions);
        }

        [Test]
        public void should_put_usenet_above_torrent_when_usenet_is_preferred()
        {
            GivenPreferredDownloadProtocol(DownloadProtocol.Usenet);

            var remoteContent1 = GivenRemoteContent(new List<Content> { GivenContent(1) }, Language.English, downloadProtocol: DownloadProtocol.Torrent);
            var remoteContent2 = GivenRemoteContent(new List<Content> { GivenContent(1) }, Language.English, downloadProtocol: DownloadProtocol.Usenet);

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteContent1));
            decisions.Add(new DownloadDecision(remoteContent2));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            qualifiedReports.First().RemoteContent.Release.DownloadProtocol.Should().Be(DownloadProtocol.Usenet);
        }

        [Test]
        public void should_put_torrent_above_usenet_when_torrent_is_preferred()
        {
            GivenPreferredDownloadProtocol(DownloadProtocol.Torrent);

            var remoteContent1 = GivenRemoteContent(new List<Content> { GivenContent(1) }, Language.English, downloadProtocol: DownloadProtocol.Torrent);
            var remoteContent2 = GivenRemoteContent(new List<Content> { GivenContent(1) }, Language.English, downloadProtocol: DownloadProtocol.Usenet);

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteContent1));
            decisions.Add(new DownloadDecision(remoteContent2));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            qualifiedReports.First().RemoteContent.Release.DownloadProtocol.Should().Be(DownloadProtocol.Torrent);
        }

        [Test]
        public void should_prefer_releases_with_more_seeders()
        {
            var remoteContent1 = GivenRemoteContent(new List<Content> { GivenContent(1) }, Language.English);
            var remoteContent2 = GivenRemoteContent(new List<Content> { GivenContent(1) }, Language.English);

            var torrentInfo1 = new TorrentInfo();
            torrentInfo1.PublishDate = DateTime.Now;
            torrentInfo1.Size = 0;
            torrentInfo1.DownloadProtocol = DownloadProtocol.Torrent;
            torrentInfo1.Seeders = 10;

            var torrentInfo2 = torrentInfo1.JsonClone();
            torrentInfo2.Seeders = 100;

            remoteContent1.Release = torrentInfo1;
            remoteContent2.Release = torrentInfo2;

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteContent1));
            decisions.Add(new DownloadDecision(remoteContent2));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            ((TorrentInfo)qualifiedReports.First().RemoteContent.Release).Seeders.Should().Be(torrentInfo2.Seeders);
        }

        [Test]
        public void should_prefer_releases_with_more_peers_given_equal_number_of_seeds()
        {
            var remoteContent1 = GivenRemoteContent(new List<Content> { GivenContent(1) }, Language.English);
            var remoteContent2 = GivenRemoteContent(new List<Content> { GivenContent(1) }, Language.English);

            var torrentInfo1 = new TorrentInfo();
            torrentInfo1.PublishDate = DateTime.Now;
            torrentInfo1.Size = 0;
            torrentInfo1.DownloadProtocol = DownloadProtocol.Torrent;
            torrentInfo1.Seeders = 10;
            torrentInfo1.Peers = 10;

            var torrentInfo2 = torrentInfo1.JsonClone();
            torrentInfo2.Peers = 100;

            remoteContent1.Release = torrentInfo1;
            remoteContent2.Release = torrentInfo2;

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteContent1));
            decisions.Add(new DownloadDecision(remoteContent2));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            ((TorrentInfo)qualifiedReports.First().RemoteContent.Release).Peers.Should().Be(torrentInfo2.Peers);
        }

        [Test]
        public void should_prefer_releases_with_more_peers_no_seeds()
        {
            var remoteContent1 = GivenRemoteContent(new List<Content> { GivenContent(1) }, Language.English);
            var remoteContent2 = GivenRemoteContent(new List<Content> { GivenContent(1) }, Language.English);

            var torrentInfo1 = new TorrentInfo();
            torrentInfo1.PublishDate = DateTime.Now;
            torrentInfo1.Size = 0;
            torrentInfo1.DownloadProtocol = DownloadProtocol.Torrent;
            torrentInfo1.Seeders = 0;
            torrentInfo1.Peers = 10;

            var torrentInfo2 = torrentInfo1.JsonClone();
            torrentInfo2.Seeders = 0;
            torrentInfo2.Peers = 100;

            remoteContent1.Release = torrentInfo1;
            remoteContent2.Release = torrentInfo2;

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteContent1));
            decisions.Add(new DownloadDecision(remoteContent2));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            ((TorrentInfo)qualifiedReports.First().RemoteContent.Release).Peers.Should().Be(torrentInfo2.Peers);
        }

        [Test]
        public void should_prefer_first_release_if_peers_and_size_are_too_similar()
        {
            var remoteContent1 = GivenRemoteContent(new List<Content> { GivenContent(1) }, Language.English);
            var remoteContent2 = GivenRemoteContent(new List<Content> { GivenContent(1) }, Language.English);

            var torrentInfo1 = new TorrentInfo();
            torrentInfo1.PublishDate = DateTime.Now;
            torrentInfo1.DownloadProtocol = DownloadProtocol.Torrent;
            torrentInfo1.Seeders = 1000;
            torrentInfo1.Peers = 10;
            torrentInfo1.Size = 200.Megabytes();

            var torrentInfo2 = torrentInfo1.JsonClone();
            torrentInfo2.Seeders = 1100;
            torrentInfo2.Peers = 10;
            torrentInfo1.Size = 250.Megabytes();

            remoteContent1.Release = torrentInfo1;
            remoteContent2.Release = torrentInfo2;

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteContent1));
            decisions.Add(new DownloadDecision(remoteContent2));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            ((TorrentInfo)qualifiedReports.First().RemoteContent.Release).Should().Be(torrentInfo1);
        }

        [Test]
        public void should_prefer_first_release_if_age_and_size_are_too_similar()
        {
            var remoteContent1 = GivenRemoteContent(new List<Content> { GivenContent(1) }, Language.English);
            var remoteContent2 = GivenRemoteContent(new List<Content> { GivenContent(1) }, Language.English);

            remoteContent1.Release.PublishDate = DateTime.UtcNow.AddDays(-100);
            remoteContent1.Release.Size = 200.Megabytes();

            remoteContent2.Release.PublishDate = DateTime.UtcNow.AddDays(-150);
            remoteContent2.Release.Size = 250.Megabytes();

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteContent1));
            decisions.Add(new DownloadDecision(remoteContent2));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            qualifiedReports.First().RemoteContent.Release.Should().Be(remoteContent1.Release);
        }

        [Test]
        public void should_prefer_criteria_over_the_number_of_peers()
        {
            var remoteContent1 = GivenRemoteContent(new List<Content> { GivenContent(1) }, Language.French);
            var remoteContent2 = GivenRemoteContent(new List<Content> { GivenContent(1) }, Language.English);

            var torrentInfo1 = new TorrentInfo();
            torrentInfo1.PublishDate = DateTime.Now;
            torrentInfo1.DownloadProtocol = DownloadProtocol.Torrent;
            torrentInfo1.Seeders = 100;
            torrentInfo1.Peers = 10;
            torrentInfo1.Size = 200.Megabytes();

            var torrentInfo2 = torrentInfo1.JsonClone();
            torrentInfo2.Seeders = 1100;
            torrentInfo2.Peers = 10;
            torrentInfo1.Size = 250.Megabytes();

            remoteContent1.Release = torrentInfo1;
            remoteContent2.Release = torrentInfo2;

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteContent1));
            decisions.Add(new DownloadDecision(remoteContent2));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            ((TorrentInfo)qualifiedReports.First().RemoteContent.Release).Should().Be(torrentInfo1);
        }

        [Test]
        public void should_prefer_higher_score_over_lower_score()
        {
            var remoteContent1 = GivenRemoteContent(new List<Content> { GivenContent(1) }, Language.English);
            var remoteContent2 = GivenRemoteContent(new List<Content> { GivenContent(1) }, Language.English);

            remoteContent1.CustomFormatScore = 10;
            remoteContent2.CustomFormatScore = 0;

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteContent1));
            decisions.Add(new DownloadDecision(remoteContent2));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            qualifiedReports.First().RemoteContent.CustomFormatScore.Should().Be(10);
        }

        [Test]
        public void sort_download_decisions_based_on_indexer_priority()
        {
            var remoteContent1 = GivenRemoteContent(new List<Content> { GivenContent(1) }, Language.English, indexerPriority: 25);
            var remoteContent2 = GivenRemoteContent(new List<Content> { GivenContent(1) }, Language.English, indexerPriority: 50);
            var remoteContent3 = GivenRemoteContent(new List<Content> { GivenContent(1) }, Language.English, indexerPriority: 1);

            var decisions = new List<DownloadDecision>();
            decisions.AddRange(new[] { new DownloadDecision(remoteContent1), new DownloadDecision(remoteContent2), new DownloadDecision(remoteContent3) });

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            qualifiedReports.First().RemoteContent.Should().Be(remoteContent3);
            qualifiedReports.Skip(1).First().RemoteContent.Should().Be(remoteContent1);
            qualifiedReports.Last().RemoteContent.Should().Be(remoteContent2);
        }

        [Test]
        public void should_not_prefer_indexer_priority_over_criteria()
        {
            var remoteContent1 = GivenRemoteContent(new List<Content> { GivenContent(1) }, Language.English, indexerPriority: 25);
            var remoteContent2 = GivenRemoteContent(new List<Content> { GivenContent(1) }, Language.French, indexerPriority: 50);
            var remoteContent3 = GivenRemoteContent(new List<Content> { GivenContent(1) }, Language.Spanish, indexerPriority: 1);
            var remoteContent4 = GivenRemoteContent(new List<Content> { GivenContent(1) }, Language.French, indexerPriority: 25);

            var decisions = new List<DownloadDecision>();
            decisions.AddRange(new[] { new DownloadDecision(remoteContent1), new DownloadDecision(remoteContent2), new DownloadDecision(remoteContent3), new DownloadDecision(remoteContent4) });

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            qualifiedReports.First().RemoteContent.Should().Be(remoteContent4);
            qualifiedReports.Skip(1).First().RemoteContent.Should().Be(remoteContent2);
            qualifiedReports.Skip(2).First().RemoteContent.Should().Be(remoteContent1);
            qualifiedReports.Last().RemoteContent.Should().Be(remoteContent3);
        }

        [Test]
        public void should_prefer_criteria_over_a_custom_format_score()
        {
            var preferred = GivenRemoteContent(new List<Content> { GivenContent(1) }, Language.French);
            var scored = GivenRemoteContent(new List<Content> { GivenContent(1) }, Language.English);

            scored.CustomFormatScore = 1000;

            Subject.PrioritizeDecisions([new DownloadDecision(scored), new DownloadDecision(preferred)])
                .First().RemoteContent.Should().Be(preferred);
        }

        [Test]
        public void should_ignore_quality_and_revision()
        {
            var younger = GivenRemoteContent(new List<Content> { GivenContent(1) }, Language.English, age: 5);
            var betterQuality = GivenRemoteContent(new List<Content> { GivenContent(1) }, Language.English, age: 100);

            younger.ParsedContentInfo.Quality = new QualityModel(Quality.SDTV);
            betterQuality.ParsedContentInfo.Quality = new QualityModel(Quality.Bluray1080p, new Revision(version: 2));

            Subject.PrioritizeDecisions([new DownloadDecision(betterQuality), new DownloadDecision(younger)])
                .First().RemoteContent.Should().Be(younger);
        }

        [Test]
        public void should_rank_the_releases_of_each_platform_with_its_own_profile()
        {
            var french = GivenRemoteContent(new List<Content> { GivenContent(1) }, Language.French);
            var english = GivenRemoteContent(new List<Content> { GivenContent(1) }, Language.English);

            _platform = PreferenceProfileTestHelpers.GetPlatform(2);
            _platform.PreferenceProfile.Languages.Reverse(0, 2);

            var otherFrench = GivenRemoteContent(new List<Content> { GivenContent(2) }, Language.French);
            var otherEnglish = GivenRemoteContent(new List<Content> { GivenContent(2) }, Language.English);

            var decisions = new[] { english, otherFrench, french, otherEnglish }.Select(r => new DownloadDecision(r)).ToList();

            Subject.PrioritizeDecisions(decisions).Select(d => d.RemoteContent)
                .Should().Equal(french, english, otherEnglish, otherFrench);
        }
    }
}
