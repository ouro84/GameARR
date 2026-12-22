using System;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles.EpisodeImport;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.EpisodeImport
{
    [TestFixture]
    public class DetectSampleFixture : CoreTest<DetectSample>
    {
        private Game _series;
        private LocalContent _localContent;

        [SetUp]
        public void Setup()
        {
            _series = Builder<Game>.CreateNew()
                                     .With(s => s.Runtime = 30)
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
                                    Quality = new QualityModel(Quality.HDTV720p),
                                };
        }

        private void GivenRuntime(int seconds)
        {
            var runtime = new TimeSpan(0, 0, seconds);

            Mocker.GetMock<IVideoFileInfoReader>()
                  .Setup(s => s.GetRunTime(It.IsAny<string>()))
                  .Returns(runtime);

            _localContent.MediaInfo = Builder<MediaInfoModel>.CreateNew().With(m => m.RunTime = runtime).Build();
        }

        [Test]
        public void should_return_false_for_flv()
        {
            _localContent.Path = @"C:\Test\some.show.s01e01.flv";

            Subject.IsSample(_localContent.Game,
                _localContent.Path).Should().Be(DetectSampleResult.NotSample);

            Mocker.GetMock<IVideoFileInfoReader>().Verify(c => c.GetRunTime(It.IsAny<string>()), Times.Never());
        }

        [Test]
        public void should_return_false_for_strm()
        {
            _localContent.Path = @"C:\Test\some.show.s01e01.strm";

            Subject.IsSample(_localContent.Game,
                _localContent.Path).Should().Be(DetectSampleResult.NotSample);

            Mocker.GetMock<IVideoFileInfoReader>().Verify(c => c.GetRunTime(It.IsAny<string>()), Times.Never());
        }

        [Test]
        public void should_use_runtime()
        {
            GivenRuntime(120);

            Subject.IsSample(_localContent.Game,
                             _localContent.Path);

            Mocker.GetMock<IVideoFileInfoReader>().Verify(v => v.GetRunTime(It.IsAny<string>()), Times.Once());
        }

        [Test]
        public void should_return_true_if_runtime_is_less_than_minimum()
        {
            GivenRuntime(60);

            Subject.IsSample(_localContent.Game,
                _localContent.Path).Should().Be(DetectSampleResult.Sample);
        }

        [Test]
        public void should_return_false_if_runtime_greater_than_minimum()
        {
            GivenRuntime(600);

            Subject.IsSample(_localContent.Game,
                _localContent.Path).Should().Be(DetectSampleResult.NotSample);
        }

        [Test]
        public void should_return_false_if_runtime_greater_than_webisode_minimum()
        {
            _series.Runtime = 6;
            GivenRuntime(299);

            Subject.IsSample(_localContent.Game,
                _localContent.Path).Should().Be(DetectSampleResult.NotSample);
        }

        [Test]
        public void should_return_false_if_runtime_greater_than_anime_short_minimum()
        {
            _series.Runtime = 2;
            GivenRuntime(60);

            Subject.IsSample(_localContent.Game,
                _localContent.Path).Should().Be(DetectSampleResult.NotSample);
        }

        [Test]
        public void should_return_true_if_runtime_less_than_anime_short_minimum()
        {
            _series.Runtime = 2;
            GivenRuntime(10);

            Subject.IsSample(_localContent.Game,
                _localContent.Path).Should().Be(DetectSampleResult.Sample);
        }

        [Test]
        public void should_check_runtime_of_platform_zero_like_any_other_port()
        {
            GivenRuntime(60);

            _localContent.Contents.First().PlatformId = 0;
            _localContent.Contents.First().Runtime = 30;

            Subject.IsSample(_localContent).Should().Be(DetectSampleResult.Sample);
        }

        [Test]
        public void should_return_indeterminate_if_mediainfo_result_is_null()
        {
            Mocker.GetMock<IVideoFileInfoReader>()
                  .Setup(s => s.GetRunTime(It.IsAny<string>()))
                  .Returns((TimeSpan?)null);

            Subject.IsSample(_localContent.Game,
                             _localContent.Path).Should().Be(DetectSampleResult.Indeterminate);

            ExceptionVerification.ExpectedErrors(1);
        }

        [Test]
        public void should_use_runtime_from_media_info()
        {
            GivenRuntime(120);

            _localContent.Game.Runtime = 30;
            _localContent.Contents.First().Runtime = 30;

            Subject.IsSample(_localContent).Should().Be(DetectSampleResult.Sample);

            Mocker.GetMock<IVideoFileInfoReader>().Verify(v => v.GetRunTime(It.IsAny<string>()), Times.Never());
        }

        [Test]
        public void should_use_runtime_from_episode_over_series()
        {
            GivenRuntime(120);

            _localContent.Game.Runtime = 5;
            _localContent.Contents.First().Runtime = 30;

            Subject.IsSample(_localContent).Should().Be(DetectSampleResult.Sample);
        }

        [Test]
        public void should_default_to_45_minutes_if_runtime_is_zero()
        {
            GivenRuntime(120);

            _localContent.Game.Runtime = 0;
            _localContent.Contents.First().Runtime = 0;

            Subject.IsSample(_localContent).Should().Be(DetectSampleResult.Sample);
        }
    }
}
