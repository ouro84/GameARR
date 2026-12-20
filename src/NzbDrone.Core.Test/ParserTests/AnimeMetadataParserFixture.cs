using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ParserTests
{
    [TestFixture]
    public class AnimeMetadataParserFixture : CoreTest
    {
        [TestCase("[SubDESU]_Show_Title_DxD_S01E07_(1280x720_x264-AAC)_[6B7FD717]", "SubDESU", "6B7FD717")]
        [TestCase("[Chihiro]_Show_Title!!_-_S01E06_[848x480_H.264_AAC][859EEAFA]", "Chihiro", "859EEAFA")]
        [TestCase("[Underwater]_Show_Title_-_S01E12_(720p)_[5C7BC4F9]", "Underwater", "5C7BC4F9")]
        [TestCase("[HorribleSubs]_Show_Title_-_S01E33_[720p]", "HorribleSubs", "")]
        [TestCase("[HorribleSubs] Show-Title - S01E13 [1080p].mkv", "HorribleSubs", "")]
        [TestCase("[Doremi].Show.Title.5.Go.Go!.S01E31.[1280x720].[C65D4B1F].mkv", "Doremi", "C65D4B1F")]
        [TestCase("[Doremi].Show.Title.5.Go.Go!.S01E31.[1280x720].mkv", "Doremi", "")]
        [TestCase("[K-F] Series Title S10E14 214", "K-F", "")]
        [TestCase("[K-F] Series Title 10x14 214", "K-F", "")]
        [TestCase("[K-F] Series Title 214 10x14", "K-F", "")]
        [TestCase("Series Title - S01E31 - 031 - The Resolution to Kill [Lunar].avi", "Lunar", "")]
        [TestCase("[ACX]Series Title S01E01 Episode Name [Kosaka] [9C57891E].mkv", "ACX", "9C57891E")]
        [TestCase("[S-T-D] Series Title! - S01E06 (1280x720 10bit AAC) [59B3F2EA].mkv", "S-T-D", "59B3F2EA")]

        // These tests are dupes of the above, except with parenthesized hashes instead of square bracket
        [TestCase("[SubDESU]_Show_Title_DxD_S01E07_(1280x720_x264-AAC)_(6B7FD717)", "SubDESU", "6B7FD717")]
        [TestCase("[Chihiro]_Show_Title!!_-_S01E06_[848x480_H.264_AAC](859EEAFA)", "Chihiro", "859EEAFA")]
        [TestCase("[Underwater]_Show_Title_-_S01E12_(720p)_(5C7BC4F9)", "Underwater", "5C7BC4F9")]
        [TestCase("[HorribleSubs]_Show_Title_-_S01E33_[720p]", "HorribleSubs", "")]
        [TestCase("[HorribleSubs] Show-Title - S01E13 [1080p].mkv", "HorribleSubs", "")]
        [TestCase("[Doremi].Show.Title.5.Go.Go!.S01E31.[1280x720].(C65D4B1F).mkv", "Doremi", "C65D4B1F")]
        [TestCase("[Doremi].Show.Title.5.Go.Go!.S01E31.[1280x720].mkv", "Doremi", "")]
        [TestCase("[K-F] Series Title S10E14 214", "K-F", "")]
        [TestCase("[K-F] Series Title 10x14 214", "K-F", "")]
        [TestCase("[K-F] Series Title 214 10x14", "K-F", "")]
        [TestCase("Series Title - S01E31 - 031 - The Resolution to Kill [Lunar].avi", "Lunar", "")]
        [TestCase("[ACX]Series Title S01E01 Episode Name [Kosaka] (9C57891E).mkv", "ACX", "9C57891E")]
        [TestCase("[S-T-D] Series Title! - S01E06 (1280x720 10bit AAC) (59B3F2EA).mkv", "S-T-D", "59B3F2EA")]
        public void should_parse_releasegroup_and_hash(string postTitle, string subGroup, string hash)
        {
            var result = Parser.Parser.ParseTitle(postTitle);
            result.Should().NotBeNull();
            result.ReleaseGroup.Should().Be(subGroup);
            result.ReleaseHash.Should().Be(hash);
        }

        [TestCase("[DHD] Series Title! - S01E08 (1280x720 10bit AAC) [8B00F2EA].mkv", "8B00F2EA")]
        [TestCase("[DHD] Series Title! - S01E10 (1280x720 10bit AAC) [10BBF2EA].mkv", "10BBF2EA")]
        [TestCase("[DHD] Series Title! - S01E08 (1280x720 10bit AAC) [008BF28B].mkv", "008BF28B")]
        [TestCase("[DHD] Series Title! - S01E10 (1280x720 10bit AAC) [000BF10B].mkv", "000BF10B")]
        [TestCase("[DHD] Series Title! - S01E08 (1280x720 8bit AAC) [8B8BF2EA].mkv", "8B8BF2EA")]
        [TestCase("[DHD] Series Title! - S01E10 (1280x720 8bit AAC) [10B10BEA].mkv", "10B10BEA")]
        public void should_parse_release_hashes_with_10b_or_8b(string postTitle, string hash)
        {
            var result = Parser.Parser.ParseTitle(postTitle);
            result.Should().NotBeNull();
            result.ReleaseHash.Should().Be(hash);
        }
    }
}
