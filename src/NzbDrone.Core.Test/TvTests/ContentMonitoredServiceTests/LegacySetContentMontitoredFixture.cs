using System;
using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.TvTests.ContentMonitoredServiceTests
{
    [TestFixture]
    public class LegacySetContentMontitoredFixture : CoreTest<ContentMonitoredService>
    {
        private Game _series;
        private List<Content> _episodes;

        [SetUp]
        public void Setup()
        {
            var seasons = 4;

            _series = Builder<Game>.CreateNew()
                                     .With(s => s.Ports = Builder<Port>.CreateListOfSize(seasons)
                                                                           .All()
                                                                           .With(n => n.Monitored = true)
                                                                           .Build()
                                                                           .ToList())
                                     .Build();

            _episodes = Builder<Content>.CreateListOfSize(seasons)
                                        .All()
                                        .With(e => e.Monitored = true)
                                        .With(e => e.ReleaseDate = DateTime.UtcNow.AddDays(-7))

                                        // Missing
                                        .TheFirst(1)
                                        .With(e => e.EpisodeFileId = 0)

                                        // Has File
                                        .TheNext(1)
                                        .With(e => e.EpisodeFileId = 1)

                                         // Future
                                        .TheNext(1)
                                        .With(e => e.EpisodeFileId = 0)
                                        .With(e => e.ReleaseDate = DateTime.UtcNow.AddDays(7))

                                        // Future/TBA
                                        .TheNext(1)
                                        .With(e => e.EpisodeFileId = 0)
                                        .With(e => e.ReleaseDate = null)
                                        .Build()
                                        .ToList();

            Mocker.GetMock<IContentService>()
                  .Setup(s => s.GetContentByGame(It.IsAny<int>()))
                  .Returns(_episodes);
        }

        private void GivenSpecials()
        {
            foreach (var episode in _episodes)
            {
                episode.PlatformId = 0;
            }

            _series.Ports = new List<Port> { new Port { Monitored = false, PlatformId = 0 } };
        }

        [Test]
        public void should_be_able_to_monitor_series_without_changing_episodes()
        {
            Subject.SetContentMonitoredStatus(_series, null);

            Mocker.GetMock<IGameService>()
                  .Verify(v => v.UpdateGame(It.IsAny<Game>(), It.IsAny<bool>(), It.IsAny<bool>()), Times.Once());

            Mocker.GetMock<IContentService>()
                  .Verify(v => v.UpdateContents(It.IsAny<List<Content>>()), Times.Never());
        }

        [Test]
        public void should_be_able_to_monitor_all_episodes()
        {
            Subject.SetContentMonitoredStatus(_series, new MonitoringOptions());

            Mocker.GetMock<IContentService>()
                  .Verify(v => v.UpdateContents(It.Is<List<Content>>(l => l.All(e => e.Monitored))));
        }

        [Test]
        public void should_be_able_to_monitor_missing_episodes_only()
        {
            var monitoringOptions = new MonitoringOptions
                                    {
                                        IgnoreContentsWithFiles = true,
                                        IgnoreContentsWithoutFiles = false
                                    };

            Subject.SetContentMonitoredStatus(_series, monitoringOptions);

            VerifyMonitored(e => !e.HasFile);
            VerifyNotMonitored(e => e.HasFile);
        }

        [Test]
        public void should_be_able_to_monitor_new_episodes_only()
        {
            var monitoringOptions = new MonitoringOptions
            {
                IgnoreContentsWithFiles = true,
                IgnoreContentsWithoutFiles = true
            };

            Subject.SetContentMonitoredStatus(_series, monitoringOptions);

            VerifyMonitored(e => e.ReleaseDate.HasValue && e.ReleaseDate.Value.After(DateTime.UtcNow));
            VerifyMonitored(e => !e.ReleaseDate.HasValue);
            VerifyNotMonitored(e => e.ReleaseDate.HasValue && e.ReleaseDate.Value.Before(DateTime.UtcNow));
        }

        [Test]
        public void should_not_monitor_missing_specials()
        {
            GivenSpecials();

            var monitoringOptions = new MonitoringOptions
            {
                IgnoreContentsWithFiles = true,
                IgnoreContentsWithoutFiles = false
            };

            Subject.SetContentMonitoredStatus(_series, monitoringOptions);

            VerifyNotMonitored(e => e.PlatformId == 0);
        }

        [Test]
        public void should_not_monitor_new_specials()
        {
            GivenSpecials();

            var monitoringOptions = new MonitoringOptions
            {
                IgnoreContentsWithFiles = true,
                IgnoreContentsWithoutFiles = true
            };

            Subject.SetContentMonitoredStatus(_series, monitoringOptions);

            VerifyNotMonitored(e => e.PlatformId == 0);
        }

        [Test]
        public void should_not_monitor_season_when_all_episodes_are_monitored_except_latest_season()
        {
            _series.Ports = Builder<Port>.CreateListOfSize(2)
                                             .All()
                                             .With(n => n.Monitored = true)
                                             .Build()
                                             .ToList();

            _episodes = Builder<Content>.CreateListOfSize(5)
                                        .All()
                                        .With(e => e.PlatformId = 1)
                                        .With(e => e.EpisodeFileId = 0)
                                        .With(e => e.ReleaseDate = DateTime.UtcNow.AddDays(-5))
                                        .TheLast(1)
                                        .With(e => e.PlatformId = 2)
                                        .Build()
                                        .ToList();

            Mocker.GetMock<IContentService>()
                  .Setup(s => s.GetContentByGame(It.IsAny<int>()))
                  .Returns(_episodes);

            var monitoringOptions = new MonitoringOptions
            {
                IgnoreContentsWithoutFiles = true
            };

            Subject.SetContentMonitoredStatus(_series, monitoringOptions);

            VerifySeasonMonitored(n => n.PlatformId == 2);
            VerifySeasonNotMonitored(n => n.PlatformId == 1);
        }

        [Test]
        public void should_ignore_episodes_when_season_is_not_monitored()
        {
            _series.Ports.ForEach(s => s.Monitored = false);

            Subject.SetContentMonitoredStatus(_series, new MonitoringOptions());

            Mocker.GetMock<IContentService>()
                  .Verify(v => v.UpdateContents(It.Is<List<Content>>(l => l.All(e => !e.Monitored))));
        }

        [Test]
        public void should_should_not_monitor_episodes_if_season_is_not_monitored()
        {
            _series = Builder<Game>.CreateNew()
                                     .With(s => s.Ports = Builder<Port>.CreateListOfSize(2)
                                                                           .TheFirst(1)
                                                                           .With(n => n.Monitored = true)
                                                                           .TheLast(1)
                                                                           .With(n => n.Monitored = false)
                                                                           .Build()
                                                                           .ToList())
                                     .Build();

            var episodes = Builder<Content>.CreateListOfSize(10)
                                           .All()
                                           .With(e => e.Monitored = true)
                                           .With(e => e.EpisodeFileId = 0)
                                           .With(e => e.ReleaseDate = DateTime.UtcNow.AddDays(-7))
                                           .TheFirst(5)
                                           .With(e => e.PlatformId = 1)
                                           .TheLast(5)
                                           .With(e => e.PlatformId = 2)
                                           .BuildList();

            Mocker.GetMock<IContentService>()
                  .Setup(s => s.GetContentByGame(It.IsAny<int>()))
                  .Returns(episodes);

            Subject.SetContentMonitoredStatus(_series, new MonitoringOptions
                                                       {
                                                           IgnoreContentsWithFiles = true,
                                                           IgnoreContentsWithoutFiles = false
                                                       });

            VerifyMonitored(e => e.PlatformId == 1);
            VerifyNotMonitored(e => e.PlatformId == 2);
            VerifySeasonMonitored(s => s.PlatformId == 1);
            VerifySeasonNotMonitored(s => s.PlatformId == 2);
        }

        private void VerifyMonitored(Func<Content, bool> predicate)
        {
            Mocker.GetMock<IContentService>()
                .Verify(v => v.UpdateContents(It.Is<List<Content>>(l => l.Where(predicate).All(e => e.Monitored))));
        }

        private void VerifyNotMonitored(Func<Content, bool> predicate)
        {
            Mocker.GetMock<IContentService>()
                .Verify(v => v.UpdateContents(It.Is<List<Content>>(l => l.Where(predicate).All(e => !e.Monitored))));
        }

        private void VerifySeasonMonitored(Func<Port, bool> predicate)
        {
            Mocker.GetMock<IGameService>()
                  .Verify(v => v.UpdateGame(It.Is<Game>(s => s.Ports.Where(predicate).All(n => n.Monitored)), It.IsAny<bool>(), It.IsAny<bool>()));
        }

        private void VerifySeasonNotMonitored(Func<Port, bool> predicate)
        {
            Mocker.GetMock<IGameService>()
                  .Verify(v => v.UpdateGame(It.Is<Game>(s => s.Ports.Where(predicate).All(n => !n.Monitored)), It.IsAny<bool>(), It.IsAny<bool>()));
        }
    }
}
