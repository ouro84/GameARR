using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Parser;

namespace NzbDrone.Core.Test.ParserTests
{
    [TestFixture]
    public class PlatformIdsFormatterFixture
    {
        [TestCase(new[] { 2 }, "Port 2")]
        [TestCase(new[] { 2, 2 }, "Port 2")]
        [TestCase(new[] { 1, 2, 3 }, "Ports 1-3")]
        [TestCase(new[] { 3, 1, 2 }, "Ports 1-3")]
        [TestCase(new[] { 1, 3, 5 }, "Ports 1, 3, 5")]
        public void should_format_platform_ids(int[] platformIds, string expected)
        {
            PlatformIdsFormatter.Format(platformIds).Should().Be(expected);
        }

        [TestCase(new[] { 2 }, "Port 02")]
        [TestCase(new[] { 1, 2 }, "Ports 01-02")]
        [TestCase(new[] { 1, 3 }, "Ports 01, 03")]
        public void should_format_platform_ids_with_number_format(int[] platformIds, string expected)
        {
            PlatformIdsFormatter.Format(platformIds, "00").Should().Be(expected);
        }
    }
}
