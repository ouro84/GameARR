using System.Data;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Datastore.Converters;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.Datastore.Converters
{
    [TestFixture]
    public class EmbeddedDocumentConverterFixture : CoreTest
    {
        private static string Serialize(ParsedContentInfo parsedContentInfo)
        {
            var converter = new EmbeddedDocumentConverter<ParsedContentInfo>();
            var parameter = new Mock<IDbDataParameter>();
            parameter.SetupProperty(p => p.Value);

            converter.SetValue(parameter.Object, parsedContentInfo);

            return (string)parameter.Object.Value;
        }

        private static ParsedContentInfo Deserialize(string json)
        {
            return new EmbeddedDocumentConverter<ParsedContentInfo>().Parse(json);
        }

        [Test]
        public void should_round_trip_season_numbers_for_a_multi_season_pack()
        {
            var parsedContentInfo = new ParsedContentInfo
            {
                GameTitle = "Series Title",
                PlatformIds = [1, 2, 3],
                FullPort = true
            };

            var json = Serialize(parsedContentInfo);
            var result = Deserialize(json);

            json.Should().NotContain("\"seasonNumber\"");

            result.PlatformIds.Should().Equal(1, 2, 3);
            result.IsMultiPort.Should().BeTrue();
        }
    }
}
