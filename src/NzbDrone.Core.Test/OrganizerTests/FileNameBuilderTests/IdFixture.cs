using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.OrganizerTests.FileNameBuilderTests
{
    [TestFixture]
    public class IdFixture : CoreTest<FileNameBuilder>
    {
        private Game _series;
        private NamingConfig _namingConfig;

        [SetUp]
        public void Setup()
        {
            _series = Builder<Game>
                      .CreateNew()
                      .With(s => s.Title = "Series Title")
                      .With(s => s.IgdbId = 12345)
                      .Build();

            _namingConfig = NamingConfig.Default;

            Mocker.GetMock<INamingConfigService>()
                  .Setup(c => c.GetConfig()).Returns(_namingConfig);
        }

        [Test]
        public void should_add_igdb_id()
        {
            _namingConfig.SeriesFolderFormat = "{Series Title} ({IgdbId})";

            Subject.GetSeriesFolder(_series)
                   .Should().Be($"Series Title ({_series.IgdbId})");
        }
    }
}
