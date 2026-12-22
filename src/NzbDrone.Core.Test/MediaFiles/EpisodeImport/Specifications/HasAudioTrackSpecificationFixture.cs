using System.IO;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles.EpisodeImport.Specifications;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.EpisodeImport.Specifications
{
    [TestFixture]
    public class HasAudioTrackSpecificationFixture : CoreTest<HasAudioTrackSpecification>
    {
        private Game _series;
        private LocalContent _localContent;
        private string _rootFolder;

        [SetUp]
        public void Setup()
        {
             _rootFolder = @"C:\Test\TV".AsOsAgnostic();

             _series = Builder<Game>.CreateNew()
                                     .With(s => s.Path = Path.Combine(_rootFolder, "30 Rock"))
                                     .Build();

             var episodes = Builder<Content>.CreateListOfSize(1)
                                           .All()
                                           .With(e => e.PlatformId = 1)
                                           .Build()
                                           .ToList();

             _localContent = new LocalContent
                                {
                                    Path = @"C:\Test\Unsorted\30 Rock\30.rock.s01e01.avi".AsOsAgnostic(),
                                    Contents = episodes,
                                    Game = _series
                                };
        }

        [Test]
        public void should_accept_if_media_info_is_null()
        {
            _localContent.MediaInfo = null;

            Subject.IsSatisfiedBy(_localContent, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_reject_if_audio_stream_count_is_0()
        {
            _localContent.MediaInfo = Builder<MediaInfoModel>.CreateNew()
                .With(m => m.AudioStreams = [])
                .Build();

            Subject.IsSatisfiedBy(_localContent, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_accept_if_audio_stream_count_is_0()
        {
            _localContent.MediaInfo = Builder<MediaInfoModel>.CreateNew()
                .With(m => m.AudioStreams =
                [
                    new MediaInfoAudioStreamModel { Language = "eng" },
                ])
                .Build();

            Subject.IsSatisfiedBy(_localContent, null).Accepted.Should().BeTrue();
        }
    }
}
