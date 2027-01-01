using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.DecisionEngineTests
{
    [TestFixture]
    public class DownloadDecisionMakerFixture : CoreTest<DownloadDecisionMaker>
    {
        private List<ReleaseInfo> _reports;
        private RemoteContent _remoteContent;

        private Mock<IDownloadDecisionEngineSpecification> _pass1;
        private Mock<IDownloadDecisionEngineSpecification> _pass2;
        private Mock<IDownloadDecisionEngineSpecification> _pass3;

        private Mock<IDownloadDecisionEngineSpecification> _fail1;
        private Mock<IDownloadDecisionEngineSpecification> _fail2;
        private Mock<IDownloadDecisionEngineSpecification> _fail3;

        private Mock<IDownloadDecisionEngineSpecification> _failDelayed1;

        [SetUp]
        public void Setup()
        {
            _pass1 = new Mock<IDownloadDecisionEngineSpecification>();
            _pass2 = new Mock<IDownloadDecisionEngineSpecification>();
            _pass3 = new Mock<IDownloadDecisionEngineSpecification>();

            _fail1 = new Mock<IDownloadDecisionEngineSpecification>();
            _fail2 = new Mock<IDownloadDecisionEngineSpecification>();
            _fail3 = new Mock<IDownloadDecisionEngineSpecification>();

            _failDelayed1 = new Mock<IDownloadDecisionEngineSpecification>();

            _pass1.Setup(c => c.IsSatisfiedBy(It.IsAny<RemoteContent>(), It.IsAny<ReleaseDecisionInformation>())).Returns(DownloadSpecDecision.Accept);
            _pass2.Setup(c => c.IsSatisfiedBy(It.IsAny<RemoteContent>(), It.IsAny<ReleaseDecisionInformation>())).Returns(DownloadSpecDecision.Accept);
            _pass3.Setup(c => c.IsSatisfiedBy(It.IsAny<RemoteContent>(), It.IsAny<ReleaseDecisionInformation>())).Returns(DownloadSpecDecision.Accept);

            _fail1.Setup(c => c.IsSatisfiedBy(It.IsAny<RemoteContent>(), It.IsAny<ReleaseDecisionInformation>())).Returns(DownloadSpecDecision.Reject(DownloadRejectionReason.Unknown, "fail1"));
            _fail2.Setup(c => c.IsSatisfiedBy(It.IsAny<RemoteContent>(), It.IsAny<ReleaseDecisionInformation>())).Returns(DownloadSpecDecision.Reject(DownloadRejectionReason.Unknown, "fail2"));
            _fail3.Setup(c => c.IsSatisfiedBy(It.IsAny<RemoteContent>(), It.IsAny<ReleaseDecisionInformation>())).Returns(DownloadSpecDecision.Reject(DownloadRejectionReason.Unknown, "fail3"));

            _failDelayed1.Setup(c => c.IsSatisfiedBy(It.IsAny<RemoteContent>(), It.IsAny<ReleaseDecisionInformation>())).Returns(DownloadSpecDecision.Reject(DownloadRejectionReason.MinimumAgeDelay, "failDelayed1"));
            _failDelayed1.SetupGet(c => c.Priority).Returns(SpecificationPriority.Disk);

            _reports = new List<ReleaseInfo> { new ReleaseInfo { Title = "[PS2] Resident Evil 4 [EU-MULTI] ISO" } };
            _remoteContent = new RemoteContent
            {
                Game = new Game(),
                Contents = new List<Content> { new Content() }
            };

            Mocker.GetMock<IParsingService>()
                  .Setup(c => c.Map(It.IsAny<ParsedContentInfo>(), It.IsAny<SearchCriteriaBase>()))
                  .Returns<ParsedContentInfo, SearchCriteriaBase>((parsed, _) =>
                  {
                      _remoteContent.ParsedContentInfo = parsed;
                      return _remoteContent;
                  });
        }

        private void GivenSpecifications(params Mock<IDownloadDecisionEngineSpecification>[] mocks)
        {
            Mocker.SetConstant<IEnumerable<IDownloadDecisionEngineSpecification>>(mocks.Select(c => c.Object));
        }

        [Test]
        public void should_call_all_specifications()
        {
            GivenSpecifications(_pass1, _pass2, _pass3, _fail1, _fail2, _fail3);

            Subject.GetRssDecision(_reports).ToList();

            _fail1.Verify(c => c.IsSatisfiedBy(_remoteContent, It.IsAny<ReleaseDecisionInformation>()), Times.Once());
            _fail2.Verify(c => c.IsSatisfiedBy(_remoteContent, It.IsAny<ReleaseDecisionInformation>()), Times.Once());
            _fail3.Verify(c => c.IsSatisfiedBy(_remoteContent, It.IsAny<ReleaseDecisionInformation>()), Times.Once());
            _pass1.Verify(c => c.IsSatisfiedBy(_remoteContent, It.IsAny<ReleaseDecisionInformation>()), Times.Once());
            _pass2.Verify(c => c.IsSatisfiedBy(_remoteContent, It.IsAny<ReleaseDecisionInformation>()), Times.Once());
            _pass3.Verify(c => c.IsSatisfiedBy(_remoteContent, It.IsAny<ReleaseDecisionInformation>()), Times.Once());
        }

        [Test]
        public void should_call_delayed_specifications_if_non_delayed_passed()
        {
            GivenSpecifications(_pass1, _failDelayed1);

            Subject.GetRssDecision(_reports).ToList();
            _failDelayed1.Verify(c => c.IsSatisfiedBy(_remoteContent, It.IsAny<ReleaseDecisionInformation>()), Times.Once());
        }

        [Test]
        public void should_not_call_delayed_specifications_if_non_delayed_failed()
        {
            GivenSpecifications(_fail1, _failDelayed1);

            Subject.GetRssDecision(_reports).ToList();

            _failDelayed1.Verify(c => c.IsSatisfiedBy(_remoteContent, It.IsAny<ReleaseDecisionInformation>()), Times.Never());
        }

        [Test]
        public void should_return_rejected_if_single_specs_fail()
        {
            GivenSpecifications(_fail1);

            var result = Subject.GetRssDecision(_reports);

            result.Single().Approved.Should().BeFalse();
        }

        [Test]
        public void should_return_rejected_if_one_of_specs_fail()
        {
            GivenSpecifications(_pass1, _fail1, _pass2, _pass3);

            var result = Subject.GetRssDecision(_reports);

            result.Single().Approved.Should().BeFalse();
        }

        [Test]
        public void should_return_pass_if_all_specs_pass()
        {
            GivenSpecifications(_pass1, _pass2, _pass3);

            var result = Subject.GetRssDecision(_reports);

            result.Single().Approved.Should().BeTrue();
        }

        [Test]
        public void should_have_same_number_of_rejections_as_specs_that_failed()
        {
            GivenSpecifications(_pass1, _pass2, _pass3, _fail1, _fail2, _fail3);

            var result = Subject.GetRssDecision(_reports);
            result.Single().Rejections.Should().HaveCount(3);
        }

        [Test]
        public void should_not_attempt_to_map_content_if_not_parsable()
        {
            GivenSpecifications(_pass1, _pass2, _pass3);

            _reports[0].Title = "[PS2][EU-MULTI][ISO]";

            Subject.GetRssDecision(_reports).ToList();

            Mocker.GetMock<IParsingService>().Verify(c => c.Map(It.IsAny<ParsedContentInfo>(), It.IsAny<SearchCriteriaBase>()), Times.Never());

            _pass1.Verify(c => c.IsSatisfiedBy(It.IsAny<RemoteContent>(), It.IsAny<ReleaseDecisionInformation>()), Times.Never());
            _pass2.Verify(c => c.IsSatisfiedBy(It.IsAny<RemoteContent>(), It.IsAny<ReleaseDecisionInformation>()), Times.Never());
            _pass3.Verify(c => c.IsSatisfiedBy(It.IsAny<RemoteContent>(), It.IsAny<ReleaseDecisionInformation>()), Times.Never());
        }

        [Test]
        public void should_return_rejected_result_for_unparsable_search()
        {
            GivenSpecifications(_pass1, _pass2, _pass3);
            _reports[0].Title = "[PS2][EU-MULTI][ISO]";

            Subject.GetSearchDecision(_reports, new SingleContentSearchCriteria()).ToList();

            Mocker.GetMock<IParsingService>().Verify(c => c.Map(It.IsAny<ParsedContentInfo>(), It.IsAny<SearchCriteriaBase>()), Times.Never());

            _pass1.Verify(c => c.IsSatisfiedBy(It.IsAny<RemoteContent>(), It.IsAny<ReleaseDecisionInformation>()), Times.Never());
            _pass2.Verify(c => c.IsSatisfiedBy(It.IsAny<RemoteContent>(), It.IsAny<ReleaseDecisionInformation>()), Times.Never());
            _pass3.Verify(c => c.IsSatisfiedBy(It.IsAny<RemoteContent>(), It.IsAny<ReleaseDecisionInformation>()), Times.Never());
        }

        [Test]
        public void should_not_attempt_to_make_decision_if_game_is_unknown()
        {
            GivenSpecifications(_pass1, _pass2, _pass3);

            _remoteContent.Game = null;

            Subject.GetRssDecision(_reports);

            _pass1.Verify(c => c.IsSatisfiedBy(It.IsAny<RemoteContent>(), It.IsAny<ReleaseDecisionInformation>()), Times.Never());
            _pass2.Verify(c => c.IsSatisfiedBy(It.IsAny<RemoteContent>(), It.IsAny<ReleaseDecisionInformation>()), Times.Never());
            _pass3.Verify(c => c.IsSatisfiedBy(It.IsAny<RemoteContent>(), It.IsAny<ReleaseDecisionInformation>()), Times.Never());
        }

        [Test]
        public void broken_report_shouldnt_blowup_the_process()
        {
            GivenSpecifications(_pass1);

            Mocker.GetMock<IParsingService>().Setup(c => c.Map(It.IsAny<ParsedContentInfo>(), It.IsAny<SearchCriteriaBase>()))
                     .Throws<TestException>();

            _reports = new List<ReleaseInfo>
                {
                    new ReleaseInfo { Title = "[PS2] Resident Evil 4 [EU-MULTI] ISO" },
                    new ReleaseInfo { Title = "[PS2] Resident Evil 4 [EU-MULTI] ISO" },
                    new ReleaseInfo { Title = "[PS2] Resident Evil 4 [EU-MULTI] ISO" }
                };

            Subject.GetRssDecision(_reports);

            Mocker.GetMock<IParsingService>().Verify(c => c.Map(It.IsAny<ParsedContentInfo>(), It.IsAny<SearchCriteriaBase>()), Times.Exactly(_reports.Count));

            ExceptionVerification.ExpectedErrors(3);
        }

        [Test]
        public void should_return_unknown_game_rejection_if_game_is_unknown()
        {
            GivenSpecifications(_pass1, _pass2, _pass3);

            _remoteContent.Game = null;

            var result = Subject.GetRssDecision(_reports);

            result.Single().Rejections.Select(r => r.Reason).Should().Equal(DownloadRejectionReason.UnknownGame);
        }

        [Test]
        public void should_only_approve_reports_for_requested_contents()
        {
            var game = new Game { Id = 1, Title = "Resident Evil 4" };
            var requested = new Content { Id = 1, GameId = game.Id, PlatformId = 9 };
            var other = new Content { Id = 2, GameId = game.Id, PlatformId = 8 };

            var criteria = new PortSearchCriteria { Contents = [requested], PlatformId = 9 };

            var reports = new List<ReleaseInfo>
            {
                new() { Title = "[PS2] Resident Evil 4 [EU-MULTI] ISO" },
                new() { Title = "[NGC] Resident Evil 4 [EU-MULTI] ISO" }
            };

            Mocker.GetMock<IParsingService>()
                .Setup(v => v.Map(It.IsAny<ParsedContentInfo>(), It.IsAny<SearchCriteriaBase>()))
                .Returns<ParsedContentInfo, SearchCriteriaBase>((p, _) =>
                    new RemoteContent
                    {
                        ParsedContentInfo = p,
                        Game = game,
                        Contents = [p.PlatformKey == "ps2" ? requested : other]
                    });

            Mocker.SetConstant<IEnumerable<IDownloadDecisionEngineSpecification>>(new List<IDownloadDecisionEngineSpecification>
            {
                Mocker.Resolve<NzbDrone.Core.DecisionEngine.Specifications.Search.ContentRequestedSpecification>()
            });

            var decisions = Subject.GetSearchDecision(reports, criteria);

            decisions.Should().HaveCount(2);
            decisions.Single(v => v.Approved).RemoteContent.Release.Should().Be(reports[0]);
        }

        [Test]
        public void should_not_guess_the_platform_that_neither_the_name_nor_the_category_tells()
        {
            GivenSpecifications(_pass1);

            _reports[0].Title = "Supraland-PLAZA";
            _reports[0].Categories = [];
            _remoteContent.Contents = [];

            Subject.GetRssDecision(_reports).Single().Rejections.Should().ContainSingle(r => r.Reason == DownloadRejectionReason.UnknownPlatform);
        }

        // Release names returned by a real indexer on 2026-12-29
        [TestCase("Siemens.TIA.Portal.V21.1 [WINx64 MULTI CRACK]", 4010, DownloadRejectionReason.NotAGame)]
        [TestCase("[ANDROID] MOBIUS.FINAL.FANTASY.V2.1.105.MULTI [APK]", 4060, DownloadRejectionReason.NotAGame)]
        [TestCase("[Android] Cryptomator.v3.2.0.PREACTIVATED MULTI [APK]", 4070, DownloadRejectionReason.NotAGame)]
        [TestCase("[PSX].[PACK].Resident.Evil.[NTSC.PAL].[ISO]", 1000, DownloadRejectionReason.MultipleGames)]
        [TestCase("[SWITCH] Snowrunner.Update.v1.26.10-SUXXORS [EU-US-JP - MULTi] NSP", 1000, DownloadRejectionReason.NoBaseGame)]
        [TestCase("[Switch] MONSTER_HUNTER_RISE_DLC_Unlocker_NSW-VENOM [EU - MULTi] NSP", 1000, DownloadRejectionReason.NoBaseGame)]
        [TestCase("Third Game v1.0 [macOS][Linux]", 4000, DownloadRejectionReason.UnknownPlatform, Description = "Not measured")]
        [TestCase("[Dreamcast 2] Resident Evil [EU] ISO", 4000, DownloadRejectionReason.UnknownPlatform)]
        [TestCase("Supraland-PLAZA", 1000, DownloadRejectionReason.UnknownPlatform)]
        [TestCase("The.Legend.of.Zelda.Breath.of.the.Wild-ElAmigos [RECOMPILED]", 4000, DownloadRejectionReason.Recomp)]
        public void should_say_why_a_release_is_refused(string title, int category, DownloadRejectionReason reason)
        {
            GivenSpecifications(_pass1);

            _reports[0].Title = title;
            _reports[0].Categories = [category];
            _remoteContent.Contents = [];

            var decision = Subject.GetRssDecision(_reports).Single();

            decision.Rejections.Select(r => r.Reason).Should().Equal(reason);
            decision.RemoteContent.DownloadAllowed.Should().BeFalse();
            decision.RemoteContent.Release.Should().Be(_reports[0]);

            _pass1.Verify(c => c.IsSatisfiedBy(It.IsAny<RemoteContent>(), It.IsAny<ReleaseDecisionInformation>()), Times.Never());
        }

        [Test]
        public void should_refuse_a_platform_outside_the_supported_ones()
        {
            GivenSpecifications(_pass1);

            _reports[0].Title = "[PS4] Astro Bot Rescue Mission (v1.04) 5.05+ [EU - MULTI] [CUSA12392] [PKG]";
            _remoteContent.Contents = [];

            var rejection = Subject.GetRssDecision(_reports).Single().Rejections.Single();

            rejection.Reason.Should().Be(DownloadRejectionReason.UnsupportedPlatform);
            rejection.Message.Should().Contain("PS4");
        }

        [Test]
        public void should_name_the_port_the_game_does_not_have()
        {
            GivenSpecifications(_pass1);

            _remoteContent.Contents = [];

            var rejection = Subject.GetRssDecision(_reports).Single().Rejections.Single();

            rejection.Reason.Should().Be(DownloadRejectionReason.MissingPort);
            rejection.Message.Should().Contain("PS2");
        }

        [Test]
        public void should_say_what_the_release_holds_before_saying_its_game_is_unknown()
        {
            GivenSpecifications(_pass1);

            _reports[0].Title = "[PSX].[PACK].Resident.Evil.[NTSC.PAL].[ISO]";
            _remoteContent.Game = null;
            _remoteContent.Contents = [];

            Subject.GetRssDecision(_reports).Single().Rejections.Select(r => r.Reason)
                .Should().Equal(DownloadRejectionReason.MultipleGames, DownloadRejectionReason.UnknownGame);
        }

        [Test]
        public void should_show_refused_releases_in_search_results()
        {
            GivenSpecifications(_pass1);

            _reports[0].Title = "[PSX].[PACK].Resident.Evil.[NTSC.PAL].[ISO]";
            _remoteContent.Contents = [];

            Subject.GetSearchDecision(_reports, new PortSearchCriteria { Contents = [] }).Single().Rejected.Should().BeTrue();
        }

        [Test]
        public void should_not_allow_download_if_game_is_unknown()
        {
            GivenSpecifications(_pass1, _pass2, _pass3);

            _remoteContent.Game = null;

            var result = Subject.GetRssDecision(_reports);

            result.Should().HaveCount(1);

            result.First().RemoteContent.DownloadAllowed.Should().BeFalse();
        }

        [Test]
        public void should_not_allow_download_if_no_contents_found()
        {
            GivenSpecifications(_pass1, _pass2, _pass3);

            _remoteContent.Contents = new List<Content>();

            var result = Subject.GetRssDecision(_reports);

            result.Should().HaveCount(1);

            result.First().RemoteContent.DownloadAllowed.Should().BeFalse();
        }

        [Test]
        public void should_return_a_decision_when_exception_is_caught()
        {
            GivenSpecifications(_pass1);

            Mocker.GetMock<IParsingService>().Setup(c => c.Map(It.IsAny<ParsedContentInfo>(), It.IsAny<SearchCriteriaBase>()))
                     .Throws<TestException>();

            _reports = new List<ReleaseInfo>
                {
                    new ReleaseInfo { Title = "[PS2] Resident Evil 4 [EU-MULTI] ISO" },
                };

            Subject.GetRssDecision(_reports).Should().HaveCount(1);

            ExceptionVerification.ExpectedErrors(1);
        }

        [Test]
        public void should_include_parsed_content_info_when_exception_is_caught()
        {
            GivenSpecifications(_pass1);

            Mocker.GetMock<IParsingService>().Setup(c => c.Map(It.IsAny<ParsedContentInfo>(), It.IsAny<SearchCriteriaBase>()))
                     .Throws<TestException>();

            _reports = new List<ReleaseInfo>
                {
                    new ReleaseInfo { Title = "[PS2] Resident Evil 4 [EU-MULTI] ISO" },
                };

            var result = Subject.GetRssDecision(_reports);

            result.Should().HaveCount(1);
            result.First().RemoteContent.ParsedContentInfo.Should().NotBeNull();

            ExceptionVerification.ExpectedErrors(1);
        }

        [Test]
        public void should_return_ambiguous_game_rejection_if_title_matches_multiple_games()
        {
            GivenSpecifications(_pass1, _pass2, _pass3);

            _remoteContent.Game = null;
            _remoteContent.AmbiguousGames = new List<Game> { new Game { Title = "Game A" }, new Game { Title = "Game B" } };

            var result = Subject.GetRssDecision(_reports);

            result.Should().HaveCount(1);
            result.First().Rejections.First().Reason.Should().Be(DownloadRejectionReason.AmbiguousGame);
            result.First().Rejections.First().Message.Should().Contain("Game A").And.Contain("Game B");
        }
    }
}
