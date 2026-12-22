using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.Download;
using NzbDrone.Core.Download.Clients;
using NzbDrone.Core.Download.Pending;
using NzbDrone.Core.Exceptions;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.Download.DownloadApprovedReportsTests
{
    [TestFixture]
    public class DownloadApprovedFixture : CoreTest<ProcessDownloadDecisions>
    {
        [SetUp]
        public void SetUp()
        {
            Mocker.GetMock<IPrioritizeDownloadDecision>()
                .Setup(v => v.PrioritizeDecisions(It.IsAny<List<DownloadDecision>>()))
                .Returns<List<DownloadDecision>>(v => v);
        }

        private Content GetContent(int id)
        {
            return Builder<Content>.CreateNew()
                            .With(e => e.Id = id)
                            .With(e => e.ContentNumber = id)
                            .Build();
        }

        private RemoteEpisode GetRemoteContent(List<Content> contents, QualityModel quality, DownloadProtocol downloadProtocol = DownloadProtocol.Usenet)
        {
            var remoteContent = new RemoteEpisode();
            remoteContent.ParsedEpisodeInfo = new ParsedEpisodeInfo();
            remoteContent.ParsedEpisodeInfo.Quality = quality;

            remoteContent.Episodes = new List<Content>();
            remoteContent.Episodes.AddRange(contents);

            remoteContent.Release = new ReleaseInfo();
            remoteContent.Release.DownloadProtocol = downloadProtocol;
            remoteContent.Release.PublishDate = DateTime.UtcNow;

            remoteContent.Series = Builder<Game>.CreateNew()
                .With(e => e.QualityProfile = new QualityProfile { Items = Qualities.QualityFixture.GetDefaultQualities() })
                .Build();

            return remoteContent;
        }

        [Test]
        public async Task should_download_report_if_content_was_not_already_downloaded()
        {
            var contents = new List<Content> { GetContent(1) };
            var remoteContent = GetRemoteContent(contents, new QualityModel(Quality.HDTV720p));

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteContent));

            await Subject.ProcessDecisions(decisions);
            Mocker.GetMock<IDownloadService>().Verify(v => v.DownloadReport(It.IsAny<RemoteEpisode>(), null), Times.Once());
        }

        [Test]
        public async Task should_only_download_content_once()
        {
            var contents = new List<Content> { GetContent(1) };
            var remoteContent = GetRemoteContent(contents, new QualityModel(Quality.HDTV720p));

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteContent));
            decisions.Add(new DownloadDecision(remoteContent));

            await Subject.ProcessDecisions(decisions);
            Mocker.GetMock<IDownloadService>().Verify(v => v.DownloadReport(It.IsAny<RemoteEpisode>(), null), Times.Once());
        }

        [Test]
        public async Task should_not_download_if_any_content_was_already_downloaded()
        {
            var remoteContent1 = GetRemoteContent(
                                                    new List<Content> { GetContent(1) },
                                                    new QualityModel(Quality.HDTV720p));

            var remoteContent2 = GetRemoteContent(
                                                    new List<Content> { GetContent(1), GetContent(2) },
                                                    new QualityModel(Quality.HDTV720p));

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteContent1));
            decisions.Add(new DownloadDecision(remoteContent2));

            await Subject.ProcessDecisions(decisions);
            Mocker.GetMock<IDownloadService>().Verify(v => v.DownloadReport(It.IsAny<RemoteEpisode>(), null), Times.Once());
        }

        [Test]
        public async Task should_return_downloaded_reports()
        {
            var contents = new List<Content> { GetContent(1) };
            var remoteContent = GetRemoteContent(contents, new QualityModel(Quality.HDTV720p));

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteContent));

            var result = await Subject.ProcessDecisions(decisions);

            result.Grabbed.Should().HaveCount(1);
        }

        [Test]
        public async Task should_return_all_downloaded_reports()
        {
            var remoteContent1 = GetRemoteContent(
                                                    new List<Content> { GetContent(1) },
                                                    new QualityModel(Quality.HDTV720p));

            var remoteContent2 = GetRemoteContent(
                                                    new List<Content> { GetContent(2) },
                                                    new QualityModel(Quality.HDTV720p));

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteContent1));
            decisions.Add(new DownloadDecision(remoteContent2));

            var result = await Subject.ProcessDecisions(decisions);

            result.Grabbed.Should().HaveCount(2);
        }

        [Test]
        public async Task should_only_return_downloaded_reports()
        {
            var remoteContent1 = GetRemoteContent(
                                                    new List<Content> { GetContent(1) },
                                                    new QualityModel(Quality.HDTV720p));

            var remoteContent2 = GetRemoteContent(
                                                    new List<Content> { GetContent(2) },
                                                    new QualityModel(Quality.HDTV720p));

            var remoteContent3 = GetRemoteContent(
                                                    new List<Content> { GetContent(2) },
                                                    new QualityModel(Quality.HDTV720p));

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteContent1));
            decisions.Add(new DownloadDecision(remoteContent2));
            decisions.Add(new DownloadDecision(remoteContent3));

            var result = await Subject.ProcessDecisions(decisions);

            result.Grabbed.Should().HaveCount(2);
        }

        [Test]
        public async Task should_not_add_to_downloaded_list_when_download_fails()
        {
            var contents = new List<Content> { GetContent(1) };
            var remoteContent = GetRemoteContent(contents, new QualityModel(Quality.HDTV720p));

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteContent));

            Mocker.GetMock<IDownloadService>().Setup(s => s.DownloadReport(It.IsAny<RemoteEpisode>(), null)).Throws(new Exception());

            var result = await Subject.ProcessDecisions(decisions);

            result.Grabbed.Should().BeEmpty();

            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_return_an_empty_list_when_none_are_approved()
        {
            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(null, new DownloadRejection(DownloadRejectionReason.Unknown, "Failure!")));
            decisions.Add(new DownloadDecision(null, new DownloadRejection(DownloadRejectionReason.Unknown, "Failure!")));

            Subject.GetQualifiedReports(decisions).Should().BeEmpty();
        }

        [Test]
        public async Task should_not_grab_if_pending()
        {
            var contents = new List<Content> { GetContent(1) };
            var remoteContent = GetRemoteContent(contents, new QualityModel(Quality.HDTV720p));

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteContent, new DownloadRejection(DownloadRejectionReason.Unknown, "Failure!", RejectionType.Temporary)));

            await Subject.ProcessDecisions(decisions);
            Mocker.GetMock<IDownloadService>().Verify(v => v.DownloadReport(It.IsAny<RemoteEpisode>(), null), Times.Never());
        }

        [Test]
        public async Task should_not_add_to_pending_if_content_was_grabbed()
        {
            var contents = new List<Content> { GetContent(1) };
            var remoteContent = GetRemoteContent(contents, new QualityModel(Quality.HDTV720p));

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteContent));
            decisions.Add(new DownloadDecision(remoteContent, new DownloadRejection(DownloadRejectionReason.Unknown, "Failure!", RejectionType.Temporary)));

            await Subject.ProcessDecisions(decisions);
            Mocker.GetMock<IPendingReleaseService>().Verify(v => v.AddMany(It.IsAny<List<Tuple<DownloadDecision, PendingReleaseReason>>>()), Times.Never());
        }

        [Test]
        public async Task should_add_to_pending_even_if_already_added_to_pending()
        {
            var contents = new List<Content> { GetContent(1) };
            var remoteContent = GetRemoteContent(contents, new QualityModel(Quality.HDTV720p));

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteContent, new DownloadRejection(DownloadRejectionReason.Unknown, "Failure!", RejectionType.Temporary)));
            decisions.Add(new DownloadDecision(remoteContent, new DownloadRejection(DownloadRejectionReason.Unknown, "Failure!", RejectionType.Temporary)));

            await Subject.ProcessDecisions(decisions);
            Mocker.GetMock<IPendingReleaseService>().Verify(v => v.AddMany(It.IsAny<List<Tuple<DownloadDecision, PendingReleaseReason>>>()), Times.Once());
        }

        [Test]
        public async Task should_add_to_failed_if_already_failed_for_that_protocol()
        {
            var contents = new List<Content> { GetContent(1) };
            var remoteContent = GetRemoteContent(contents, new QualityModel(Quality.HDTV720p));

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteContent));
            decisions.Add(new DownloadDecision(remoteContent));

            Mocker.GetMock<IDownloadService>().Setup(s => s.DownloadReport(It.IsAny<RemoteEpisode>(), null))
                  .Throws(new DownloadClientUnavailableException("Download client failed"));

            await Subject.ProcessDecisions(decisions);
            Mocker.GetMock<IDownloadService>().Verify(v => v.DownloadReport(It.IsAny<RemoteEpisode>(), null), Times.Once());
        }

        [Test]
        public async Task should_not_add_to_failed_if_failed_for_a_different_protocol()
        {
            var contents = new List<Content> { GetContent(1) };
            var remoteContent = GetRemoteContent(contents, new QualityModel(Quality.HDTV720p), DownloadProtocol.Usenet);
            var remoteContent2 = GetRemoteContent(contents, new QualityModel(Quality.HDTV720p), DownloadProtocol.Torrent);

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteContent));
            decisions.Add(new DownloadDecision(remoteContent2));

            Mocker.GetMock<IDownloadService>().Setup(s => s.DownloadReport(It.Is<RemoteEpisode>(r => r.Release.DownloadProtocol == DownloadProtocol.Usenet), null))
                  .Throws(new DownloadClientUnavailableException("Download client failed"));

            await Subject.ProcessDecisions(decisions);
            Mocker.GetMock<IDownloadService>().Verify(v => v.DownloadReport(It.Is<RemoteEpisode>(r => r.Release.DownloadProtocol == DownloadProtocol.Usenet), null), Times.Once());
            Mocker.GetMock<IDownloadService>().Verify(v => v.DownloadReport(It.Is<RemoteEpisode>(r => r.Release.DownloadProtocol == DownloadProtocol.Torrent), null), Times.Once());
        }

        [Test]
        public async Task should_add_to_rejected_if_release_unavailable_on_indexer()
        {
            var contents = new List<Content> { GetContent(1) };
            var remoteContent = GetRemoteContent(contents, new QualityModel(Quality.HDTV720p));

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteContent));

            Mocker.GetMock<IDownloadService>()
                  .Setup(s => s.DownloadReport(It.IsAny<RemoteEpisode>(), null))
                  .Throws(new ReleaseUnavailableException(remoteContent.Release, "That 404 Error is not just a Quirk"));

            var result = await Subject.ProcessDecisions(decisions);

            result.Grabbed.Should().BeEmpty();
            result.Rejected.Should().NotBeEmpty();

            ExceptionVerification.ExpectedWarns(1);
        }
    }
}
