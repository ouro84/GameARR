using System.Collections.Generic;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.History;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.ContentImport.Aggregation.Aggregators;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Platforms;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.ContentImport.Aggregation.Aggregators
{
    [TestFixture]
    public class AggregateCriteriaFixture : CoreTest<AggregateCriteria>
    {
        private LocalContent _localContent;

        [SetUp]
        public void Setup()
        {
            _localContent = new LocalContent
            {
                Path = @"C:\Test\Downloads\Silent Hill 2\sh2.iso".AsOsAgnostic(),
                SceneSource = true,
                Contents = [new Content { Id = 1, PlatformId = 5 }]
            };

            GivenPlatform("ps2");

            Mocker.SetConstant<IDiskElementService>(Mocker.Resolve<DiskElementService>());
        }

        private void GivenPlatform(string key)
        {
            Mocker.GetMock<IPlatformService>().Setup(s => s.GetById(5)).Returns(new Platform { Id = 5, Key = key });
        }

        private void GivenGrabbedRelease(ReleaseCriteria criteria)
        {
            _localContent.Release = new GrabbedReleaseInfo(new List<ContentHistory> { new() { ContentId = 1, Criteria = criteria } });
        }

        private ReleaseCriteria Aggregate()
        {
            return Subject.Aggregate(_localContent, null).Criteria;
        }

        [Test]
        public void should_prefer_the_criteria_of_the_grabbed_release()
        {
            GivenGrabbedRelease(new ReleaseCriteria { Regions = [Region.Europe], Formats = ["CHD"] });
            _localContent.DownloadClientContentInfo = GameReleaseParser.Parse("[PS2] Silent Hill 2 [US] ISO");

            Aggregate().Should().BeEquivalentTo(new ReleaseCriteria { Regions = [Region.Europe], Formats = ["CHD"] });
        }

        [Test]
        public void should_read_the_name_of_a_download_that_was_not_grabbed()
        {
            _localContent.DownloadClientContentInfo = GameReleaseParser.Parse("[PS2] Silent Hill 2 [US] CHD");
            _localContent.FolderContentInfo = GameReleaseParser.Parse("[PS2] Silent Hill 2 [JP] CSO");

            Aggregate().Should().BeEquivalentTo(new ReleaseCriteria { Regions = [Region.Usa], Formats = ["CHD"] });
        }

        [Test]
        public void should_read_the_name_of_the_folder_without_a_download()
        {
            _localContent.FolderContentInfo = GameReleaseParser.Parse("[PS2] Silent Hill 2 [JP] CSO");

            Aggregate().Should().BeEquivalentTo(new ReleaseCriteria { Regions = [Region.Japan], Formats = ["CSO"] });
        }

        [Test]
        public void should_not_take_a_plain_file_name_for_a_release()
        {
            _localContent.FileContentInfo = GameReleaseParser.Parse("Silent Hill 2");

            Aggregate().Should().BeNull();
        }

        [Test]
        public void should_leave_the_criteria_of_a_file_found_by_a_disk_scan_unknown()
        {
            _localContent.SceneSource = false;
            _localContent.FileContentInfo = GameReleaseParser.Parse("[PS2] Silent Hill 2 [JP] ISO");

            Aggregate().Should().BeNull();
        }

        [TestCase("ps2", "sh2.iso", "ISO")]
        [TestCase("ps1", "ff7.cue", Description = "An index without its images is not a game")]
        [TestCase("ps2", "readme.txt")]
        [TestCase("switch", "game.iso", Description = "ISO is not a Switch format")]
        [TestCase("pc", "game.iso")]
        public void should_read_a_missing_format_from_the_extension(string platformKey, string fileName, params string[] expected)
        {
            GivenPlatform(platformKey);
            GivenGrabbedRelease(new ReleaseCriteria());
            _localContent.Path = (@"C:\Test\Downloads\" + fileName).AsOsAgnostic();

            Aggregate().Formats.Should().Equal(expected);
        }

        [Test]
        public void should_not_change_the_criteria_of_the_history()
        {
            var criteria = new ReleaseCriteria { Regions = [Region.Europe] };
            GivenGrabbedRelease(criteria);

            Aggregate().Formats.Should().Equal("ISO");

            criteria.Formats.Should().BeEmpty();
        }
    }
}
