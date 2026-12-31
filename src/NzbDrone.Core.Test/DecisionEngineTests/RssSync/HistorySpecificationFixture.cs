using System;
using System.Collections.Generic;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.DecisionEngine.Specifications.RssSync;
using NzbDrone.Core.History;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.CustomFormats;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.DecisionEngineTests.RssSync
{
    [TestFixture]
    public class HistorySpecificationFixture : CoreTest<HistorySpecification>
    {
        private const int FIRST_CONTENT_ID = 1;
        private const int SECOND_CONTENT_ID = 2;

        private HistorySpecification _upgradeHistory;

        private RemoteContent _parseResultMulti;
        private RemoteContent _parseResultSingle;
        private Tuple<QualityModel, Language> _upgradableQuality;
        private Tuple<QualityModel, Language> _notupgradableQuality;
        private Game _fakeGame;

        [SetUp]
        public void Setup()
        {
            Mocker.Resolve<UpgradableSpecification>();
            _upgradeHistory = Mocker.Resolve<HistorySpecification>();

            CustomFormatsTestHelpers.GivenCustomFormats();

            var singleContentList = new List<Content> { new Content { Id = FIRST_CONTENT_ID, PlatformId = 12, ContentNumber = 3 } };
            var doubleContentList = new List<Content>
            {
                                                            new Content { Id = FIRST_CONTENT_ID, PlatformId = 12, ContentNumber = 3 },
                                                            new Content { Id = SECOND_CONTENT_ID, PlatformId = 12, ContentNumber = 4 },
                                                            new Content { Id = 3, PlatformId = 12, ContentNumber = 5 }
            };

            _fakeGame = Builder<Game>.CreateNew()
                .With(c => c.QualityProfile = new QualityProfile
                {
                    UpgradeAllowed = true,
                    Cutoff = Quality.Bluray1080p.Id,
                    FormatItems = CustomFormatsTestHelpers.GetSampleFormatItems("None"),
                    MinFormatScore = 0,
                    Items = Qualities.QualityFixture.GetDefaultQualities()
                })
                .Build();

            _parseResultMulti = new RemoteContent
            {
                Game = _fakeGame,
                ParsedContentInfo = new ParsedContentInfo { Quality = new QualityModel(Quality.DVD, new Revision(version: 2)), Criteria = new ReleaseCriteria { Languages = new List<Language> { Language.English } } },
                Contents = doubleContentList,
                CustomFormats = new List<CustomFormat>()
            };

            _parseResultSingle = new RemoteContent
            {
                Game = _fakeGame,
                ParsedContentInfo = new ParsedContentInfo { Quality = new QualityModel(Quality.DVD, new Revision(version: 2)), Criteria = new ReleaseCriteria { Languages = new List<Language> { Language.English } } },
                Contents = singleContentList,
                CustomFormats = new List<CustomFormat>()
            };

            _upgradableQuality = new Tuple<QualityModel, Language>(new QualityModel(Quality.SDTV, new Revision(version: 1)), Language.English);

            _notupgradableQuality = new Tuple<QualityModel, Language>(new QualityModel(Quality.HDTV1080p, new Revision(version: 2)), Language.English);

            Mocker.GetMock<IConfigService>()
                  .SetupGet(s => s.EnableCompletedDownloadHandling)
                  .Returns(true);

            Mocker.GetMock<ICustomFormatCalculationService>()
                  .Setup(x => x.ParseCustomFormat(It.IsAny<ContentHistory>(), It.IsAny<Game>()))
                  .Returns(new List<CustomFormat>());
        }

        private void GivenMostRecentForContent(int contentId, string downloadId, Tuple<QualityModel, Language> quality, DateTime date, ContentHistoryEventType eventType)
        {
            Mocker.GetMock<IHistoryService>().Setup(s => s.MostRecentForContent(contentId))
                  .Returns(new ContentHistory { DownloadId = downloadId, Quality = quality.Item1, Date = date, EventType = eventType, Languages = new List<Language> { quality.Item2 } });
        }

        private void GivenCdhDisabled()
        {
            Mocker.GetMock<IConfigService>()
                  .SetupGet(s => s.EnableCompletedDownloadHandling)
                  .Returns(false);
        }

        [Test]
        public void should_return_true_if_it_is_a_search()
        {
            _upgradeHistory.IsSatisfiedBy(_parseResultMulti, new ReleaseDecisionInformation(false, new PortSearchCriteria())).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_latest_history_item_is_null()
        {
            Mocker.GetMock<IHistoryService>().Setup(s => s.MostRecentForContent(It.IsAny<int>())).Returns((ContentHistory)null);
            _upgradeHistory.IsSatisfiedBy(_parseResultMulti, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_latest_history_item_is_not_grabbed()
        {
            GivenMostRecentForContent(FIRST_CONTENT_ID, string.Empty, _notupgradableQuality, DateTime.UtcNow, ContentHistoryEventType.DownloadFailed);
            _upgradeHistory.IsSatisfiedBy(_parseResultMulti, new()).Accepted.Should().BeTrue();
        }

// [Test]
//        public void should_return_true_if_latest_history_has_a_download_id_and_cdh_is_enabled()
//        {
//            GivenMostRecentForContent(FIRST_CONTENT_ID, "test", _notupgradableQuality, DateTime.UtcNow, HistoryEventType.Grabbed);
//            _upgradeHistory.IsSatisfiedBy(_parseResultMulti, new()).Accepted.Should().BeTrue();
//        }

        [Test]
        public void should_return_true_if_latest_history_item_is_older_than_twelve_hours()
        {
            GivenMostRecentForContent(FIRST_CONTENT_ID, string.Empty, _notupgradableQuality, DateTime.UtcNow.AddHours(-13), ContentHistoryEventType.Grabbed);
            _upgradeHistory.IsSatisfiedBy(_parseResultMulti, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_upgradable_if_only_content_is_upgradable()
        {
            GivenMostRecentForContent(FIRST_CONTENT_ID, string.Empty, _upgradableQuality, DateTime.UtcNow, ContentHistoryEventType.Grabbed);
            _upgradeHistory.IsSatisfiedBy(_parseResultSingle, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_upgradable_if_both_contents_are_upgradable()
        {
            GivenMostRecentForContent(FIRST_CONTENT_ID, string.Empty, _upgradableQuality, DateTime.UtcNow, ContentHistoryEventType.Grabbed);
            GivenMostRecentForContent(SECOND_CONTENT_ID, string.Empty, _upgradableQuality, DateTime.UtcNow, ContentHistoryEventType.Grabbed);
            _upgradeHistory.IsSatisfiedBy(_parseResultMulti, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_not_be_upgradable_if_both_contents_are_not_upgradable()
        {
            GivenMostRecentForContent(FIRST_CONTENT_ID, string.Empty, _notupgradableQuality, DateTime.UtcNow, ContentHistoryEventType.Grabbed);
            GivenMostRecentForContent(SECOND_CONTENT_ID, string.Empty, _notupgradableQuality, DateTime.UtcNow, ContentHistoryEventType.Grabbed);
            _upgradeHistory.IsSatisfiedBy(_parseResultMulti, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_be_not_upgradable_if_only_first_contents_is_upgradable()
        {
            GivenMostRecentForContent(FIRST_CONTENT_ID, string.Empty, _upgradableQuality, DateTime.UtcNow, ContentHistoryEventType.Grabbed);
            GivenMostRecentForContent(FIRST_CONTENT_ID, string.Empty, _notupgradableQuality, DateTime.UtcNow, ContentHistoryEventType.Grabbed);
            _upgradeHistory.IsSatisfiedBy(_parseResultMulti, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_be_not_upgradable_if_only_second_contents_is_upgradable()
        {
            GivenMostRecentForContent(FIRST_CONTENT_ID, string.Empty, _notupgradableQuality, DateTime.UtcNow, ContentHistoryEventType.Grabbed);
            GivenMostRecentForContent(SECOND_CONTENT_ID, string.Empty, _upgradableQuality, DateTime.UtcNow, ContentHistoryEventType.Grabbed);
            _upgradeHistory.IsSatisfiedBy(_parseResultMulti, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_not_be_upgradable_if_content_is_of_same_quality_as_existing()
        {
            _fakeGame.QualityProfile = new QualityProfile { Cutoff = Quality.Bluray1080p.Id, Items = Qualities.QualityFixture.GetDefaultQualities() };
            _parseResultSingle.ParsedContentInfo.Quality = new QualityModel(Quality.WEBDL1080p, new Revision(version: 1));
            _upgradableQuality = new Tuple<QualityModel, Language>(new QualityModel(Quality.WEBDL1080p, new Revision(version: 1)), Language.English);

            GivenMostRecentForContent(FIRST_CONTENT_ID, string.Empty, _upgradableQuality, DateTime.UtcNow, ContentHistoryEventType.Grabbed);

            _upgradeHistory.IsSatisfiedBy(_parseResultSingle, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_not_be_upgradable_if_cutoff_already_met()
        {
            _fakeGame.QualityProfile = new QualityProfile { Cutoff = Quality.WEBDL1080p.Id, Items = Qualities.QualityFixture.GetDefaultQualities() };
            _parseResultSingle.ParsedContentInfo.Quality = new QualityModel(Quality.WEBDL1080p, new Revision(version: 1));
            _upgradableQuality = new Tuple<QualityModel, Language>(new QualityModel(Quality.WEBDL1080p, new Revision(version: 1)), Language.Spanish);

            GivenMostRecentForContent(FIRST_CONTENT_ID, string.Empty, _upgradableQuality, DateTime.UtcNow, ContentHistoryEventType.Grabbed);

            _upgradeHistory.IsSatisfiedBy(_parseResultSingle, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_false_if_latest_history_item_is_only_one_hour_old()
        {
            GivenMostRecentForContent(FIRST_CONTENT_ID, string.Empty, _notupgradableQuality, DateTime.UtcNow.AddHours(-1), ContentHistoryEventType.Grabbed);
            _upgradeHistory.IsSatisfiedBy(_parseResultMulti, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_false_if_latest_history_has_a_download_id_and_cdh_is_disabled()
        {
            GivenCdhDisabled();
            GivenMostRecentForContent(FIRST_CONTENT_ID, "test", _upgradableQuality, DateTime.UtcNow.AddDays(-100), ContentHistoryEventType.Grabbed);
            _upgradeHistory.IsSatisfiedBy(_parseResultMulti, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_false_if_cutoff_already_met_and_cdh_is_disabled()
        {
            GivenCdhDisabled();
            _fakeGame.QualityProfile = new QualityProfile { Cutoff = Quality.WEBDL1080p.Id, Items = Qualities.QualityFixture.GetDefaultQualities() };
            _parseResultSingle.ParsedContentInfo.Quality = new QualityModel(Quality.Bluray1080p, new Revision(version: 1));
            _upgradableQuality = new Tuple<QualityModel, Language>(new QualityModel(Quality.WEBDL1080p, new Revision(version: 1)), Language.Spanish);

            GivenMostRecentForContent(FIRST_CONTENT_ID, "test", _upgradableQuality, DateTime.UtcNow.AddDays(-100), ContentHistoryEventType.Grabbed);

            _upgradeHistory.IsSatisfiedBy(_parseResultSingle, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_false_if_only_content_is_not_upgradable_and_cdh_is_disabled()
        {
            GivenCdhDisabled();
            GivenMostRecentForContent(FIRST_CONTENT_ID, "test", _notupgradableQuality, DateTime.UtcNow.AddDays(-100), ContentHistoryEventType.Grabbed);
            _upgradeHistory.IsSatisfiedBy(_parseResultSingle, new()).Accepted.Should().BeFalse();
        }
    }
}
