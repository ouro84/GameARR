using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ParserTests
{
    [TestFixture]
    public class UnicodeReleaseParserFixture : CoreTest
    {
        [TestCase("[Subz] My Series - S０１E１５８ [h264 10-bit][1080p]", "My Series", 1, 158)]
        public void should_parse_unicode_digits(string postTitle, string title, int platformId, int contentNumber)
        {
            var result = Parser.Parser.ParseTitle(postTitle);
            result.Should().NotBeNull();
            result.GameTitle.Should().Be(title);
            result.PlatformIds.Should().Equal(platformId);
            result.ContentNumbers.Should().Equal(contentNumber);
            result.FullPort.Should().BeFalse();
        }

        [TestCase("【高清剧集网发布 www.DDHDTV.com】当我飞奔向你[全24集][国语音轨+简繁英字幕].Series.Towards.You.S01.2023.1080p.NF.WEB-DL.H264.DDP2.0-SeeWEB", "Series Towards You", "SeeWEB", 1)]
        public void should_parse_full_port_releases(string postTitle, string title, string releaseGroup, int platformId)
        {
            postTitle = XmlCleaner.ReplaceUnicode(postTitle);

            var result = Parser.Parser.ParseTitle(postTitle);
            result.Should().NotBeNull();
            result.ReleaseGroup.Should().Be(releaseGroup);
            result.ContentNumbers.Should().BeEmpty();
            result.GameTitle.Should().Be(title);
            result.FullPort.Should().BeTrue();
            result.PlatformIds.Should().Equal(platformId);
        }

        [TestCase("【高清剧集网发布 www.DDHDTV.com】当我飞奔向你[第01-15集][国语配音+中文字幕].Series.Towards.You.S01.2023.2160p.YK.WEB-DL.H265.AAC-BlackTV", "Series Towards You", "BlackTV", 1, new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15 })]
        public void should_parse_multi_content_release(string postTitle, string title, string releaseGroup, int platformId, int[] contentNumbers)
        {
            postTitle = XmlCleaner.ReplaceUnicode(postTitle);

            var result = Parser.Parser.ParseTitle(postTitle);
            result.PlatformIds.Should().Equal(platformId);
            result.ContentNumbers.Should().BeEquivalentTo(contentNumbers);
            result.GameTitle.Should().Be(title);
            result.FullPort.Should().BeFalse();
        }
    }
}
