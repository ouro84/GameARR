using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles.EpisodeImport.Specifications;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.MediaFiles.EpisodeImport.Specifications
{
    [TestFixture]
    public class NotSampleSpecificationFixture : CoreTest<NotSampleSpecification>
    {
        private Game _series;
        private LocalContent _localContent;

        [SetUp]
        public void Setup()
        {
            _series = Builder<Game>.CreateNew()
                                     .Build();

            var episodes = Builder<Content>.CreateListOfSize(1)
                                           .All()
                                           .With(e => e.PlatformId = 1)
                                           .Build()
                                           .ToList();

            _localContent = new LocalContent
                                {
                                    Path = @"C:\Test\30 Rock\30.rock.s01e01.avi",
                                    Contents = episodes,
                                    Game = _series,
                                    Quality = new QualityModel(Quality.HDTV720p)
                                };
        }

        [Test]
        public void should_return_true_for_existing_file()
        {
            _localContent.ExistingFile = true;
            Subject.IsSatisfiedBy(_localContent, null).Accepted.Should().BeTrue();
        }
    }
}
