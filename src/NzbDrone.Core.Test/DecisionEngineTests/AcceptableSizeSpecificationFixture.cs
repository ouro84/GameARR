using System;
using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.DecisionEngineTests
{
    [TestFixture]

    public class AcceptableSizeSpecificationFixture : CoreTest<AcceptableSizeSpecification>
    {
        private RemoteEpisode _parseResultMultiSet;
        private RemoteEpisode _parseResultMulti;
        private RemoteEpisode _parseResultSingle;
        private Game _series;

        [SetUp]
        public void Setup()
        {
            _series = Builder<Game>.CreateNew()
                                    .With(c => c.QualityProfile = (LazyLoaded<QualityProfile>)new QualityProfile
                                    {
                                        Cutoff = Quality.SDTV.Id, Items = new List<QualityProfileQualityItem>
                                        {
                                            new QualityProfileQualityItem
                                            {
                                                Quality = Quality.SDTV,
                                                MinSize = 2,
                                                MaxSize = 10
                                            },
                                            new QualityProfileQualityItem
                                            {
                                                Quality = Quality.RAWHD,
                                                MinSize = 2,
                                                MaxSize = null
                                            },
                                            new QualityProfileQualityItem
                                            {
                                                Name = "WEB 720p",
                                                Items = new List<QualityProfileQualityItem>
                                                {
                                                    new QualityProfileQualityItem
                                                    {
                                                        Quality = Quality.WEBDL720p,
                                                        MinSize = 2,
                                                        MaxSize = 20,
                                                    },
                                                    new QualityProfileQualityItem
                                                    {
                                                        Quality = Quality.WEBRip720p,
                                                        MinSize = 2,
                                                        MaxSize = 20,
                                                    }
                                                }
                                            }
                                        }
                                    })
                                    .Build();

            _parseResultMultiSet = new RemoteEpisode
                                    {
                                        Series = _series,
                                        Release = new ReleaseInfo(),
                                        ParsedEpisodeInfo = new ParsedEpisodeInfo { Quality = new QualityModel(Quality.SDTV, new Revision(version: 2)) },
                                        Episodes = Builder<Content>.CreateListOfSize(6)
                                            .All()
                                            .With(s => s.PlatformId = 1)
                                            .With(s => s.Runtime = 30)
                                            .BuildList()
                                    };

            _parseResultMulti = new RemoteEpisode
                                    {
                                        Series = _series,
                                        Release = new ReleaseInfo(),
                                        ParsedEpisodeInfo = new ParsedEpisodeInfo { Quality = new QualityModel(Quality.SDTV, new Revision(version: 2)) },
                                        Episodes = Builder<Content>.CreateListOfSize(2)
                                            .All()
                                            .With(s => s.PlatformId = 1)
                                            .With(s => s.Runtime = 30)
                                            .BuildList()
                                    };

            _parseResultSingle = new RemoteEpisode
                                    {
                                        Series = _series,
                                        Release = new ReleaseInfo(),
                                        ParsedEpisodeInfo = new ParsedEpisodeInfo { Quality = new QualityModel(Quality.SDTV, new Revision(version: 2)) },
                                        Episodes = new List<Content>
                                        {
                                            Builder<Content>.CreateNew()
                                                .With(s => s.PlatformId = 1)
                                                .With(s => s.ContentNumber = 1)
                                                .With(s => s.Runtime = 30)
                                                .Build()
                                        }
                                    };

            Mocker.GetMock<IQualityDefinitionService>()
                .Setup(v => v.Get(It.IsAny<Quality>()))
                .Returns<Quality>(v => Quality.DefaultQualityDefinitions.First(c => c.Quality == v));
        }

        private void WithSize(int? minSize, int? maxSize)
        {
            _series.QualityProfile.Value.Items[0].MinSize = minSize;
            _series.QualityProfile.Value.Items[0].MaxSize = maxSize;
        }

        private void GivenNoRuntime(RemoteEpisode remoteEpisode, int platformId)
        {
            _series.Runtime = 0;
            remoteEpisode.Release.Size = 200.Megabytes();
            remoteEpisode.Episodes.ForEach(e =>
            {
                e.PlatformId = platformId;
                e.ReleaseDate = DateTime.UtcNow;
                e.Runtime = 0;
            });
        }

        [TestCase(30, 50, false)]
        [TestCase(30, 250, true)]
        [TestCase(30, 500, false)]
        [TestCase(60, 100, false)]
        [TestCase(60, 500, true)]
        [TestCase(60, 1000, false)]
        public void single_episode(int runtime, int sizeInMegaBytes, bool expectedResult)
        {
            _series.Runtime = runtime;
            _parseResultSingle.Series = _series;
            _parseResultSingle.Release.Size = sizeInMegaBytes.Megabytes();
            _parseResultSingle.Episodes.First().Id = 5;
            _parseResultSingle.Episodes.First().Runtime = runtime;

            Subject.IsSatisfiedBy(_parseResultSingle, new()).Accepted.Should().Be(expectedResult);
        }

        [TestCase(250, true)]
        [TestCase(500, false)]
        public void should_use_content_runtime_over_game_runtime(int sizeInMegaBytes, bool expectedResult)
        {
            _series.Runtime = 60;
            _parseResultSingle.Release.Size = sizeInMegaBytes.Megabytes();
            _parseResultSingle.Episodes.First().Runtime = 30;

            Subject.IsSatisfiedBy(_parseResultSingle, new()).Accepted.Should().Be(expectedResult);
        }

        [TestCase(30, 50 * 2, false)]
        [TestCase(30, 250 * 2, true)]
        [TestCase(30, 500 * 2, false)]
        [TestCase(60, 100 * 2, false)]
        [TestCase(60, 500 * 2, true)]
        [TestCase(60, 1000 * 2, false)]
        public void multi_episode(int runtime, int sizeInMegaBytes, bool expectedResult)
        {
            _series.Runtime = runtime;
            _parseResultMulti.Series = _series;
            _parseResultMulti.Release.Size = sizeInMegaBytes.Megabytes();
            _parseResultMulti.Episodes.ForEach(e => e.Runtime = runtime);

            Subject.IsSatisfiedBy(_parseResultMulti, new()).Accepted.Should().Be(expectedResult);
        }

        [TestCase(30, 50 * 6, false)]
        [TestCase(30, 250 * 6, true)]
        [TestCase(30, 500 * 6, false)]
        [TestCase(60, 100 * 6, false)]
        [TestCase(60, 500 * 6, true)]
        [TestCase(60, 1000 * 6, false)]
        public void multiset_episode(int runtime, int sizeInMegaBytes, bool expectedResult)
        {
            _series.Runtime = runtime;
            _parseResultMultiSet.Series = _series;
            _parseResultMultiSet.Release.Size = sizeInMegaBytes.Megabytes();
            _parseResultMultiSet.Episodes.ForEach(e => e.Runtime = runtime);

            Subject.IsSatisfiedBy(_parseResultMultiSet, new()).Accepted.Should().Be(expectedResult);
        }

        [Test]
        public void should_return_true_if_size_is_zero()
        {
            WithSize(10, 20);

            _series.Runtime = 30;
            _parseResultSingle.Series = _series;
            _parseResultSingle.Release.Size = 0;
            _parseResultSingle.Episodes.First().Runtime = 30;

            Subject.IsSatisfiedBy(_parseResultSingle, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_unlimited_30_minute()
        {
            WithSize(2, null);

            _series.Runtime = 30;
            _parseResultSingle.Series = _series;
            _parseResultSingle.Release.Size = 18457280000;
            _parseResultSingle.Episodes.First().Runtime = 30;

            Subject.IsSatisfiedBy(_parseResultSingle, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_unlimited_60_minute()
        {
            WithSize(2, null);

            _series.Runtime = 60;
            _parseResultSingle.Series = _series;
            _parseResultSingle.Release.Size = 36857280000;
            _parseResultSingle.Episodes.First().Runtime = 60;

            Subject.IsSatisfiedBy(_parseResultSingle, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_use_grouped_quality_limits()
        {
            _parseResultSingle.ParsedEpisodeInfo.Quality = new QualityModel(Quality.WEBDL720p);

            _series.Runtime = 30;
            _parseResultSingle.Series = _series;
            _parseResultSingle.Release.Size = 500.Megabytes();
            _parseResultSingle.Episodes.First().Runtime = 30;

            Subject.IsSatisfiedBy(_parseResultSingle, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_RAWHD()
        {
            _parseResultSingle.ParsedEpisodeInfo.Quality = new QualityModel(Quality.RAWHD);

            _series.Runtime = 45;
            _parseResultSingle.Series = _series;
            _parseResultSingle.Release.Size = 8000.Megabytes();
            _parseResultSingle.Episodes.First().Runtime = 30;

            Subject.IsSatisfiedBy(_parseResultSingle, new()).Accepted.Should().BeTrue();
        }

        [TestCase(1)]
        [TestCase(2)]
        public void should_reject_single_content_when_every_runtime_is_zero(int platformId)
        {
            GivenNoRuntime(_parseResultSingle, platformId);

            Subject.IsSatisfiedBy(_parseResultSingle, new()).Reason.Should().Be(DownloadRejectionReason.UnknownRuntime);
        }

        [TestCase(1)]
        [TestCase(2)]
        public void should_reject_multiple_contents_when_every_runtime_is_zero(int platformId)
        {
            GivenNoRuntime(_parseResultMulti, platformId);

            Subject.IsSatisfiedBy(_parseResultMulti, new()).Reason.Should().Be(DownloadRejectionReason.UnknownRuntime);
        }

        [Test]
        public void should_use_series_runtime_if_episode_runtime_is_not_set()
        {
            _series.Runtime = 30;

            _parseResultSingle.Series = _series;
            _parseResultSingle.Release.Size = 200.Megabytes();
            _parseResultSingle.Episodes.First().Runtime = 0;

            Subject.IsSatisfiedBy(_parseResultSingle, new()).Accepted.Should().Be(true);
        }
    }
}
