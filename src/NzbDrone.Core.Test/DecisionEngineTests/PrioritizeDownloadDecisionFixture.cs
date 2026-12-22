using System;
using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Profiles.Delay;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.DecisionEngineTests
{
    [TestFixture]
    public class PrioritizeDownloadDecisionFixture : CoreTest<DownloadDecisionPriorizationService>
    {
        private Game _series;

        [SetUp]
        public void Setup()
        {
            GivenPreferredDownloadProtocol(DownloadProtocol.Usenet);

            _series = Builder<Game>.CreateNew()
                .With(e => e.Runtime = 60)
                .With(e => e.QualityProfile = new QualityProfile
                {
                    Items = Qualities.QualityFixture.GetDefaultQualities()
                })
                .Build();
        }

        private void GivenPreferredSize(QualityProfile qualityProfile, double? size)
        {
            foreach (var qualityOrGroup in qualityProfile.Items)
            {
                if (qualityOrGroup.Quality != null)
                {
                    qualityOrGroup.PreferredSize = size;
                }
                else
                {
                    qualityOrGroup.Items.ForEach(i => i.PreferredSize = size);
                }
            }
        }

        private Content GivenEpisode(int id)
        {
            return Builder<Content>.CreateNew()
                            .With(e => e.Id = id)
                            .With(e => e.ContentNumber = id)
                            .With(e => e.Runtime = 0)
                            .Build();
        }

        private RemoteContent GivenRemoteContent(List<Content> episodes, QualityModel quality, Language language, int age = 0, long size = 0, DownloadProtocol downloadProtocol = DownloadProtocol.Usenet, int indexerPriority = 25)
        {
            var remoteContent = new RemoteContent();
            remoteContent.ParsedContentInfo = new ParsedContentInfo();
            remoteContent.ParsedContentInfo.Quality = quality;
            remoteContent.ParsedContentInfo.Languages = new List<Language> { language };

            remoteContent.Contents = new List<Content>();
            remoteContent.Contents.AddRange(episodes);

            remoteContent.Release = new ReleaseInfo();
            remoteContent.Release.PublishDate = DateTime.Now.AddDays(-age);
            remoteContent.Release.Size = size;
            remoteContent.Release.DownloadProtocol = downloadProtocol;
            remoteContent.Release.IndexerPriority = indexerPriority;

            remoteContent.Game = _series;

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
        public void should_put_reals_before_non_reals()
        {
            var remoteContent1 = GivenRemoteContent(new List<Content> { GivenEpisode(1) }, new QualityModel(Quality.HDTV720p, new Revision(version: 1, real: 0)), Language.English);
            var remoteContent2 = GivenRemoteContent(new List<Content> { GivenEpisode(1) }, new QualityModel(Quality.HDTV720p, new Revision(version: 1, real: 1)), Language.English);

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteContent1));
            decisions.Add(new DownloadDecision(remoteContent2));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            qualifiedReports.First().RemoteContent.ParsedContentInfo.Quality.Revision.Real.Should().Be(1);
        }

        [Test]
        public void should_put_propers_before_non_propers()
        {
            var remoteContent1 = GivenRemoteContent(new List<Content> { GivenEpisode(1) }, new QualityModel(Quality.HDTV720p, new Revision(version: 1)), Language.English);
            var remoteContent2 = GivenRemoteContent(new List<Content> { GivenEpisode(1) }, new QualityModel(Quality.HDTV720p, new Revision(version: 2)), Language.English);

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteContent1));
            decisions.Add(new DownloadDecision(remoteContent2));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            qualifiedReports.First().RemoteContent.ParsedContentInfo.Quality.Revision.Version.Should().Be(2);
        }

        [Test]
        public void should_put_higher_quality_before_lower()
        {
            var remoteContent1 = GivenRemoteContent(new List<Content> { GivenEpisode(1) }, new QualityModel(Quality.SDTV), Language.English);
            var remoteContent2 = GivenRemoteContent(new List<Content> { GivenEpisode(1) }, new QualityModel(Quality.HDTV720p), Language.English);

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteContent1));
            decisions.Add(new DownloadDecision(remoteContent2));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            qualifiedReports.First().RemoteContent.ParsedContentInfo.Quality.Quality.Should().Be(Quality.HDTV720p);
        }

        [Test]
        public void should_order_by_lowest_number_of_episodes()
        {
            var remoteContent1 = GivenRemoteContent(new List<Content> { GivenEpisode(2) }, new QualityModel(Quality.HDTV720p), Language.English);
            var remoteContent2 = GivenRemoteContent(new List<Content> { GivenEpisode(1) }, new QualityModel(Quality.HDTV720p), Language.English);

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteContent1));
            decisions.Add(new DownloadDecision(remoteContent2));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            qualifiedReports.First().RemoteContent.Contents.First().ContentNumber.Should().Be(1);
        }

        [Test]
        public void should_order_by_lowest_number_of_episodes_with_multiple_episodes()
        {
            var remoteContent1 = GivenRemoteContent(new List<Content> { GivenEpisode(2), GivenEpisode(3) }, new QualityModel(Quality.HDTV720p), Language.English);
            var remoteContent2 = GivenRemoteContent(new List<Content> { GivenEpisode(1), GivenEpisode(2) }, new QualityModel(Quality.HDTV720p), Language.English);

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteContent1));
            decisions.Add(new DownloadDecision(remoteContent2));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            qualifiedReports.First().RemoteContent.Contents.First().ContentNumber.Should().Be(1);
        }

        [Test]
        public void should_order_by_age_then_largest_rounded_to_200mb()
        {
            var remoteContentSd = GivenRemoteContent(new List<Content> { GivenEpisode(1) }, new QualityModel(Quality.SDTV), Language.English, size: 100.Megabytes(), age: 1);
            var remoteContentHdSmallOld = GivenRemoteContent(new List<Content> { GivenEpisode(1) }, new QualityModel(Quality.HDTV720p), Language.English, size: 1200.Megabytes(), age: 1000);
            var remoteContentSmallYoung = GivenRemoteContent(new List<Content> { GivenEpisode(1) }, new QualityModel(Quality.HDTV720p), Language.English, size: 1250.Megabytes(), age: 10);
            var remoteContentHdLargeYoung = GivenRemoteContent(new List<Content> { GivenEpisode(1) }, new QualityModel(Quality.HDTV720p), Language.English, size: 3000.Megabytes(), age: 1);

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteContentSd));
            decisions.Add(new DownloadDecision(remoteContentHdSmallOld));
            decisions.Add(new DownloadDecision(remoteContentSmallYoung));
            decisions.Add(new DownloadDecision(remoteContentHdLargeYoung));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            qualifiedReports.First().RemoteContent.Should().Be(remoteContentHdLargeYoung);
        }

        [Test]
        public void should_order_by_closest_to_preferred_size_if_both_under()
        {
            // 200 MB/Min * 60 Min Runtime = 12000 MB
            GivenPreferredSize(_series.QualityProfile.Value, 200);

            var remoteContentSmall = GivenRemoteContent(new List<Content> { GivenEpisode(1) }, new QualityModel(Quality.HDTV720p), Language.English, size: 1200.Megabytes(), age: 1);
            var remoteContentLarge = GivenRemoteContent(new List<Content> { GivenEpisode(1) }, new QualityModel(Quality.HDTV720p), Language.English, size: 10000.Megabytes(), age: 1);

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteContentSmall));
            decisions.Add(new DownloadDecision(remoteContentLarge));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            qualifiedReports.First().RemoteContent.Should().Be(remoteContentLarge);
        }

        [Test]
        public void should_order_by_closest_to_preferred_size_if_preferred_is_in_between()
        {
            // 46 MB/Min * 60 Min Runtime = 6900 MB
            GivenPreferredSize(_series.QualityProfile.Value, 46);

            var remoteContent1 = GivenRemoteContent(new List<Content> { GivenEpisode(1) }, new QualityModel(Quality.HDTV720p), Language.English, size: 500.Megabytes(), age: 1);
            var remoteContent2 = GivenRemoteContent(new List<Content> { GivenEpisode(1) }, new QualityModel(Quality.HDTV720p), Language.English, size: 2000.Megabytes(), age: 1);
            var remoteContent3 = GivenRemoteContent(new List<Content> { GivenEpisode(1) }, new QualityModel(Quality.HDTV720p), Language.English, size: 3000.Megabytes(), age: 1);
            var remoteContent4 = GivenRemoteContent(new List<Content> { GivenEpisode(1) }, new QualityModel(Quality.HDTV720p), Language.English, size: 5000.Megabytes(), age: 1);

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteContent1));
            decisions.Add(new DownloadDecision(remoteContent2));
            decisions.Add(new DownloadDecision(remoteContent3));
            decisions.Add(new DownloadDecision(remoteContent4));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            qualifiedReports.First().RemoteContent.Should().Be(remoteContent3);
        }

        [Test]
        public void should_order_by_closest_to_preferred_size_of_the_whole_release()
        {
            // 46 MB/Min * (10 episodes * 60 Min Runtime) = 27600 MB
            GivenPreferredSize(_series.QualityProfile.Value, 46);

            var episodes = Builder<Content>.CreateListOfSize(10)
                                           .All()
                                           .With(e => e.Runtime = 60)
                                           .Build()
                                           .ToList();

            var remoteContentSmall = GivenRemoteContent(episodes, new QualityModel(Quality.HDTV720p), Language.English, size: 12000.Megabytes(), age: 1);
            var remoteContentLarge = GivenRemoteContent(episodes, new QualityModel(Quality.HDTV720p), Language.English, size: 26000.Megabytes(), age: 1);

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteContentSmall));
            decisions.Add(new DownloadDecision(remoteContentLarge));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            qualifiedReports.First().RemoteContent.Should().Be(remoteContentLarge);
        }

        [Test]
        public void should_order_by_youngest()
        {
            var remoteContent1 = GivenRemoteContent(new List<Content> { GivenEpisode(1) }, new QualityModel(Quality.HDTV720p), Language.English, age: 10);
            var remoteContent2 = GivenRemoteContent(new List<Content> { GivenEpisode(1) }, new QualityModel(Quality.HDTV720p), Language.English, age: 5);

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteContent1));
            decisions.Add(new DownloadDecision(remoteContent2));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            qualifiedReports.First().RemoteContent.Should().Be(remoteContent2);
        }

        [Test]
        public void should_not_throw_if_no_episodes_are_found()
        {
            var remoteContent1 = GivenRemoteContent(new List<Content> { GivenEpisode(1) }, new QualityModel(Quality.HDTV720p), Language.English, size: 500.Megabytes());
            var remoteContent2 = GivenRemoteContent(new List<Content> { GivenEpisode(1) }, new QualityModel(Quality.HDTV720p), Language.English, size: 500.Megabytes());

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

            var remoteContent1 = GivenRemoteContent(new List<Content> { GivenEpisode(1) }, new QualityModel(Quality.HDTV720p), Language.English, downloadProtocol: DownloadProtocol.Torrent);
            var remoteContent2 = GivenRemoteContent(new List<Content> { GivenEpisode(1) }, new QualityModel(Quality.HDTV720p), Language.English, downloadProtocol: DownloadProtocol.Usenet);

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

            var remoteContent1 = GivenRemoteContent(new List<Content> { GivenEpisode(1) }, new QualityModel(Quality.HDTV720p), Language.English, downloadProtocol: DownloadProtocol.Torrent);
            var remoteContent2 = GivenRemoteContent(new List<Content> { GivenEpisode(1) }, new QualityModel(Quality.HDTV720p), Language.English, downloadProtocol: DownloadProtocol.Usenet);

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteContent1));
            decisions.Add(new DownloadDecision(remoteContent2));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            qualifiedReports.First().RemoteContent.Release.DownloadProtocol.Should().Be(DownloadProtocol.Torrent);
        }

        [Test]
        public void should_prefer_season_pack_above_single_episode()
        {
            var remoteContent1 = GivenRemoteContent(new List<Content> { GivenEpisode(1), GivenEpisode(2) }, new QualityModel(Quality.HDTV720p), Language.English);
            var remoteContent2 = GivenRemoteContent(new List<Content> { GivenEpisode(1) }, new QualityModel(Quality.HDTV720p), Language.English);

            remoteContent1.ParsedContentInfo.FullPort = true;

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteContent1));
            decisions.Add(new DownloadDecision(remoteContent2));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            qualifiedReports.First().RemoteContent.ParsedContentInfo.FullPort.Should().BeTrue();
        }

        [Test]
        public void should_prefer_single_episode_over_multi_episode()
        {
            var remoteContent1 = GivenRemoteContent(new List<Content> { GivenEpisode(1), GivenEpisode(2) }, new QualityModel(Quality.HDTV720p), Language.English);
            var remoteContent2 = GivenRemoteContent(new List<Content> { GivenEpisode(1) }, new QualityModel(Quality.HDTV720p), Language.English);

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteContent1));
            decisions.Add(new DownloadDecision(remoteContent2));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            qualifiedReports.First().RemoteContent.Contents.Count.Should().Be(remoteContent2.Contents.Count);
        }

        [Test]
        public void should_prefer_releases_with_more_seeders()
        {
            var remoteContent1 = GivenRemoteContent(new List<Content> { GivenEpisode(1) }, new QualityModel(Quality.HDTV720p), Language.English);
            var remoteContent2 = GivenRemoteContent(new List<Content> { GivenEpisode(1) }, new QualityModel(Quality.HDTV720p), Language.English);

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
            var remoteContent1 = GivenRemoteContent(new List<Content> { GivenEpisode(1) }, new QualityModel(Quality.HDTV720p), Language.English);
            var remoteContent2 = GivenRemoteContent(new List<Content> { GivenEpisode(1) }, new QualityModel(Quality.HDTV720p), Language.English);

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
            var remoteContent1 = GivenRemoteContent(new List<Content> { GivenEpisode(1) }, new QualityModel(Quality.HDTV720p), Language.English);
            var remoteContent2 = GivenRemoteContent(new List<Content> { GivenEpisode(1) }, new QualityModel(Quality.HDTV720p), Language.English);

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
            var remoteContent1 = GivenRemoteContent(new List<Content> { GivenEpisode(1) }, new QualityModel(Quality.HDTV720p), Language.English);
            var remoteContent2 = GivenRemoteContent(new List<Content> { GivenEpisode(1) }, new QualityModel(Quality.HDTV720p), Language.English);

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
            var remoteContent1 = GivenRemoteContent(new List<Content> { GivenEpisode(1) }, new QualityModel(Quality.HDTV720p), Language.English);
            var remoteContent2 = GivenRemoteContent(new List<Content> { GivenEpisode(1) }, new QualityModel(Quality.HDTV720p), Language.English);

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
        public void should_prefer_quality_over_the_number_of_peers()
        {
            var remoteContent1 = GivenRemoteContent(new List<Content> { GivenEpisode(1) }, new QualityModel(Quality.Bluray1080p), Language.English);
            var remoteContent2 = GivenRemoteContent(new List<Content> { GivenEpisode(1) }, new QualityModel(Quality.SDTV), Language.English);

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
        public void should_put_higher_quality_before_lower_always()
        {
            var remoteContent1 = GivenRemoteContent(new List<Content> { GivenEpisode(1) }, new QualityModel(Quality.SDTV), Language.French);
            var remoteContent2 = GivenRemoteContent(new List<Content> { GivenEpisode(1) }, new QualityModel(Quality.HDTV720p), Language.German);

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteContent1));
            decisions.Add(new DownloadDecision(remoteContent2));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            qualifiedReports.First().RemoteContent.ParsedContentInfo.Quality.Quality.Should().Be(Quality.HDTV720p);
        }

        [Test]
        public void should_prefer_higher_score_over_lower_score()
        {
            var remoteContent1 = GivenRemoteContent(new List<Content> { GivenEpisode(1) }, new QualityModel(Quality.WEBDL1080p), Language.English);
            var remoteContent2 = GivenRemoteContent(new List<Content> { GivenEpisode(1) }, new QualityModel(Quality.WEBDL1080p), Language.English);

            remoteContent1.CustomFormatScore = 10;
            remoteContent2.CustomFormatScore = 0;

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteContent1));
            decisions.Add(new DownloadDecision(remoteContent2));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            qualifiedReports.First().RemoteContent.CustomFormatScore.Should().Be(10);
        }

        [Test]
        public void should_prefer_proper_over_score_when_download_propers_is_prefer_and_upgrade()
        {
            Mocker.GetMock<IConfigService>()
                  .Setup(s => s.DownloadPropersAndRepacks)
                  .Returns(ProperDownloadTypes.PreferAndUpgrade);

            var remoteContent1 = GivenRemoteContent(new List<Content> { GivenEpisode(1) }, new QualityModel(Quality.WEBDL1080p, new Revision(1)), Language.English);
            var remoteContent2 = GivenRemoteContent(new List<Content> { GivenEpisode(1) }, new QualityModel(Quality.WEBDL1080p, new Revision(2)), Language.English);

            remoteContent1.CustomFormatScore = 10;
            remoteContent2.CustomFormatScore = 0;

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteContent1));
            decisions.Add(new DownloadDecision(remoteContent2));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            qualifiedReports.First().RemoteContent.ParsedContentInfo.Quality.Revision.Version.Should().Be(2);
        }

        [Test]
        public void should_prefer_proper_over_score_when_download_propers_is_do_not_upgrade()
        {
            Mocker.GetMock<IConfigService>()
                  .Setup(s => s.DownloadPropersAndRepacks)
                  .Returns(ProperDownloadTypes.DoNotUpgrade);

            var remoteContent1 = GivenRemoteContent(new List<Content> { GivenEpisode(1) }, new QualityModel(Quality.WEBDL1080p, new Revision(1)), Language.English);
            var remoteContent2 = GivenRemoteContent(new List<Content> { GivenEpisode(1) }, new QualityModel(Quality.WEBDL1080p, new Revision(2)), Language.English);

            remoteContent1.CustomFormatScore = 10;
            remoteContent2.CustomFormatScore = 0;

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteContent1));
            decisions.Add(new DownloadDecision(remoteContent2));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            qualifiedReports.First().RemoteContent.ParsedContentInfo.Quality.Revision.Version.Should().Be(2);
        }

        [Test]
        public void should_prefer_score_over_proper_when_download_propers_is_do_not_prefer()
        {
            Mocker.GetMock<IConfigService>()
                  .Setup(s => s.DownloadPropersAndRepacks)
                  .Returns(ProperDownloadTypes.DoNotPrefer);

            var remoteContent1 = GivenRemoteContent(new List<Content> { GivenEpisode(1) }, new QualityModel(Quality.WEBDL1080p, new Revision(1)), Language.English);
            var remoteContent2 = GivenRemoteContent(new List<Content> { GivenEpisode(1) }, new QualityModel(Quality.WEBDL1080p, new Revision(2)), Language.English);

            remoteContent1.CustomFormatScore = 10;
            remoteContent2.CustomFormatScore = 0;

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteContent1));
            decisions.Add(new DownloadDecision(remoteContent2));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            qualifiedReports.First().RemoteContent.ParsedContentInfo.Quality.Quality.Should().Be(Quality.WEBDL1080p);
            qualifiedReports.First().RemoteContent.ParsedContentInfo.Quality.Revision.Version.Should().Be(1);
            qualifiedReports.First().RemoteContent.CustomFormatScore.Should().Be(10);
        }

        [Test]
        public void should_prefer_score_over_real_when_download_propers_is_do_not_prefer()
        {
            Mocker.GetMock<IConfigService>()
                  .Setup(s => s.DownloadPropersAndRepacks)
                  .Returns(ProperDownloadTypes.DoNotPrefer);

            var remoteContent1 = GivenRemoteContent(new List<Content> { GivenEpisode(1) }, new QualityModel(Quality.WEBDL1080p, new Revision(1, 0)), Language.English);
            var remoteContent2 = GivenRemoteContent(new List<Content> { GivenEpisode(1) }, new QualityModel(Quality.WEBDL1080p, new Revision(1, 1)), Language.English);

            remoteContent1.CustomFormatScore = 10;
            remoteContent2.CustomFormatScore = 0;

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteContent1));
            decisions.Add(new DownloadDecision(remoteContent2));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            qualifiedReports.First().RemoteContent.ParsedContentInfo.Quality.Quality.Should().Be(Quality.WEBDL1080p);
            qualifiedReports.First().RemoteContent.ParsedContentInfo.Quality.Revision.Version.Should().Be(1);
            qualifiedReports.First().RemoteContent.ParsedContentInfo.Quality.Revision.Real.Should().Be(0);
            qualifiedReports.First().RemoteContent.CustomFormatScore.Should().Be(10);
        }

        [Test]
        public void sort_download_decisions_based_on_indexer_priority()
        {
            var remoteContent1 = GivenRemoteContent(new List<Content> { GivenEpisode(1) }, new QualityModel(Quality.WEBDL1080p, new Revision(1)), Language.English, indexerPriority: 25);
            var remoteContent2 = GivenRemoteContent(new List<Content> { GivenEpisode(1) }, new QualityModel(Quality.WEBDL1080p, new Revision(1)), Language.English, indexerPriority: 50);
            var remoteContent3 = GivenRemoteContent(new List<Content> { GivenEpisode(1) }, new QualityModel(Quality.WEBDL1080p, new Revision(1)), Language.English, indexerPriority: 1);

            var decisions = new List<DownloadDecision>();
            decisions.AddRange(new[] { new DownloadDecision(remoteContent1), new DownloadDecision(remoteContent2), new DownloadDecision(remoteContent3) });

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            qualifiedReports.First().RemoteContent.Should().Be(remoteContent3);
            qualifiedReports.Skip(1).First().RemoteContent.Should().Be(remoteContent1);
            qualifiedReports.Last().RemoteContent.Should().Be(remoteContent2);
        }

        [Test]
        public void ensure_download_decisions_indexer_priority_is_not_perfered_over_quality()
        {
            var remoteContent1 = GivenRemoteContent(new List<Content> { GivenEpisode(1) }, new QualityModel(Quality.HDTV720p, new Revision(1)), Language.English, indexerPriority: 25);
            var remoteContent2 = GivenRemoteContent(new List<Content> { GivenEpisode(1) }, new QualityModel(Quality.WEBDL1080p, new Revision(1)), Language.English, indexerPriority: 50);
            var remoteContent3 = GivenRemoteContent(new List<Content> { GivenEpisode(1) }, new QualityModel(Quality.SDTV, new Revision(1)), Language.English, indexerPriority: 1);
            var remoteContent4 = GivenRemoteContent(new List<Content> { GivenEpisode(1) }, new QualityModel(Quality.WEBDL1080p, new Revision(1)), Language.English, indexerPriority: 25);

            var decisions = new List<DownloadDecision>();
            decisions.AddRange(new[] { new DownloadDecision(remoteContent1), new DownloadDecision(remoteContent2), new DownloadDecision(remoteContent3), new DownloadDecision(remoteContent4) });

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            qualifiedReports.First().RemoteContent.Should().Be(remoteContent4);
            qualifiedReports.Skip(1).First().RemoteContent.Should().Be(remoteContent2);
            qualifiedReports.Skip(2).First().RemoteContent.Should().Be(remoteContent1);
            qualifiedReports.Last().RemoteContent.Should().Be(remoteContent3);
        }
    }
}
