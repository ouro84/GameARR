using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.Download;
using NzbDrone.Core.MediaFiles.ContentImport;
using NzbDrone.Core.MediaFiles.ContentImport.Aggregation;
using NzbDrone.Core.MediaFiles.ContentImport.Manual;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Platforms;
using NzbDrone.Core.Profiles;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Test.Profiles.Preferences;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.ContentImport.Manual
{
    [TestFixture]
    public class ManualImportServiceFixture : CoreTest<ManualImportService>
    {
        private Game _game;
        private Platform _platform;
        private string _path;

        [SetUp]
        public void Setup()
        {
            _game = Builder<Game>.CreateNew()
                .With(s => s.Path = @"C:\Games\Game Title".AsOsAgnostic())
                .Build();

            _path = @"C:\Downloads\Game.Title-GROUP\game.mkv".AsOsAgnostic();

            Mocker.GetMock<IGameService>()
                  .Setup(s => s.GetGame(_game.Id))
                  .Returns(_game);

            Mocker.GetMock<IContentService>()
                  .Setup(s => s.GetContents(It.IsAny<IEnumerable<int>>()))
                  .Returns(new List<Content> { new Content { Id = 1, PlatformId = 2, ContentNumber = 1 } });

            Mocker.GetMock<IAggregationService>()
                  .Setup(s => s.Augment(It.IsAny<LocalContent>(), It.IsAny<DownloadClientItem>()))
                  .Returns<LocalContent, DownloadClientItem>((l, d) => l);

            _platform = PreferenceProfileTestHelpers.GetPlatform(2);

            Mocker.GetMock<IPlatformService>().Setup(s => s.GetById(2)).Returns(_platform);
        }

        private void GivenRejections(params ImportRejection[] rejections)
        {
            Mocker.GetMock<IMakeImportDecision>()
                  .Setup(s => s.GetDecision(It.IsAny<LocalContent>(), It.IsAny<DownloadClientItem>()))
                  .Returns<LocalContent, DownloadClientItem>((l, d) => new ImportDecision(l, rejections));
        }

        private ManualImportItem Reprocess()
        {
            return Subject.ReprocessItem(_path, null, _game.Id, 2, new List<int> { 1 }, null, null, 0);
        }

        [Test]
        public void should_keep_the_rejections_when_contents_were_picked()
        {
            GivenRejections(new ImportRejection(ImportRejectionReason.NoGameFile, "No game file"));

            Reprocess().Rejections.Select(r => r.Reason).Should().Equal(ImportRejectionReason.NoGameFile);
        }

        [Test]
        public void should_take_the_custom_format_score_from_the_profile_of_the_platform()
        {
            var customFormat = new CustomFormat("Repack") { Id = 1 };

            _platform.PreferenceProfile.CustomFormatItems = [new ProfileFormatItem { Format = customFormat, Score = 5 }];

            Mocker.GetMock<ILocalContentCustomFormatCalculationService>()
                  .Setup(s => s.ParseContentCustomFormats(It.IsAny<LocalContent>()))
                  .Returns([customFormat]);

            GivenRejections();

            Reprocess().CustomFormatScore.Should().Be(5);
        }

        [Test]
        public void should_show_the_criteria_of_the_name_before_contents_are_picked()
        {
            var path = @"C:\Downloads\[PS2] Silent Hill 2 [EU] ISO.iso".AsOsAgnostic();
            var item = Subject.ReprocessItem(path, null, _game.Id, 2, new List<int>(), null, null, 0);

            item.Criteria.Should().NotBeNull();
            item.Criteria.Regions.Should().Equal(Region.Europe);
        }

        [Test]
        public void should_leave_the_criteria_unknown_when_the_name_gives_none()
        {
            Subject.ReprocessItem(_path, null, _game.Id, 2, new List<int>(), null, null, 0).Criteria.Should().BeNull();
        }
    }
}
