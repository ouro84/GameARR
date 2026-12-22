using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.DecisionEngineTests
{
    [TestFixture]
    public class RepackSpecificationFixture : CoreTest<RepackSpecification>
    {
        private ParsedContentInfo _parsedContentInfo;
        private List<Content> _episodes;

        [SetUp]
        public void Setup()
        {
            Mocker.Resolve<UpgradableSpecification>();

            _parsedContentInfo = Builder<ParsedContentInfo>.CreateNew()
                                                           .With(p => p.Quality = new QualityModel(Quality.SDTV,
                                                               new Revision(2, 0, false)))
                                                           .With(p => p.ReleaseGroup = "Sonarr")
                                                           .Build();

            _episodes = Builder<Content>.CreateListOfSize(1)
                                        .All()
                                        .With(e => e.EpisodeFileId = 0)
                                        .BuildList();
        }

        [Test]
        public void should_return_true_if_it_is_not_a_repack()
        {
            var remoteContent = Builder<RemoteContent>.CreateNew()
                                                      .With(e => e.ParsedContentInfo = _parsedContentInfo)
                                                      .With(e => e.Contents = _episodes)
                                                      .Build();

            Subject.IsSatisfiedBy(remoteContent, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_there_are_is_no_episode_file()
        {
            _parsedContentInfo.Quality.Revision.IsRepack = true;

            var remoteContent = Builder<RemoteContent>.CreateNew()
                                                      .With(e => e.ParsedContentInfo = _parsedContentInfo)
                                                      .With(e => e.Contents = _episodes)
                                                      .Build();

            Subject.IsSatisfiedBy(remoteContent, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_is_a_repack_for_a_different_quality()
        {
            _parsedContentInfo.Quality.Revision.IsRepack = true;
            _episodes.First().EpisodeFileId = 1;
            _episodes.First().EpisodeFile = Builder<EpisodeFile>.CreateNew()
                                                                .With(e => e.Quality = new QualityModel(Quality.DVD))
                                                                .With(e => e.ReleaseGroup = "Sonarr")
                                                                .Build();

            var remoteContent = Builder<RemoteContent>.CreateNew()
                                                      .With(e => e.ParsedContentInfo = _parsedContentInfo)
                                                      .With(e => e.Contents = _episodes)
                                                      .Build();

            Subject.IsSatisfiedBy(remoteContent, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_is_a_repack_for_existing_file()
        {
            _parsedContentInfo.Quality.Revision.IsRepack = true;
            _episodes.First().EpisodeFileId = 1;
            _episodes.First().EpisodeFile = Builder<EpisodeFile>.CreateNew()
                                                                .With(e => e.Quality = new QualityModel(Quality.SDTV))
                                                                .With(e => e.ReleaseGroup = "Sonarr")
                                                                .Build();

            var remoteContent = Builder<RemoteContent>.CreateNew()
                                                      .With(e => e.ParsedContentInfo = _parsedContentInfo)
                                                      .With(e => e.Contents = _episodes)
                                                      .Build();

            Subject.IsSatisfiedBy(remoteContent, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_false_if_is_a_repack_for_a_different_file()
        {
            _parsedContentInfo.Quality.Revision.IsRepack = true;
            _episodes.First().EpisodeFileId = 1;
            _episodes.First().EpisodeFile = Builder<EpisodeFile>.CreateNew()
                                                                .With(e => e.Quality = new QualityModel(Quality.SDTV))
                                                                .With(e => e.ReleaseGroup = "NotSonarr")
                                                                .Build();

            var remoteContent = Builder<RemoteContent>.CreateNew()
                                                      .With(e => e.ParsedContentInfo = _parsedContentInfo)
                                                      .With(e => e.Contents = _episodes)
                                                      .Build();

            Subject.IsSatisfiedBy(remoteContent, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_false_if_release_group_for_existing_file_is_unknown()
        {
            _parsedContentInfo.Quality.Revision.IsRepack = true;
            _episodes.First().EpisodeFileId = 1;
            _episodes.First().EpisodeFile = Builder<EpisodeFile>.CreateNew()
                                                                .With(e => e.Quality = new QualityModel(Quality.SDTV))
                                                                .With(e => e.ReleaseGroup = "")
                                                                .Build();

            var remoteContent = Builder<RemoteContent>.CreateNew()
                                                      .With(e => e.ParsedContentInfo = _parsedContentInfo)
                                                      .With(e => e.Contents = _episodes)
                                                      .Build();

            Subject.IsSatisfiedBy(remoteContent, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_false_if_release_group_for_release_is_unknown()
        {
            _parsedContentInfo.Quality.Revision.IsRepack = true;
            _parsedContentInfo.ReleaseGroup = null;

            _episodes.First().EpisodeFileId = 1;
            _episodes.First().EpisodeFile = Builder<EpisodeFile>.CreateNew()
                                                                .With(e => e.Quality = new QualityModel(Quality.SDTV))
                                                                .With(e => e.ReleaseGroup = "Sonarr")
                                                                .Build();

            var remoteContent = Builder<RemoteContent>.CreateNew()
                                                      .With(e => e.ParsedContentInfo = _parsedContentInfo)
                                                      .With(e => e.Contents = _episodes)
                                                      .Build();

            Subject.IsSatisfiedBy(remoteContent, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_true_when_repacks_are_not_preferred()
        {
            Mocker.GetMock<IConfigService>()
            .Setup(s => s.DownloadPropersAndRepacks)
            .Returns(ProperDownloadTypes.DoNotPrefer);

            _parsedContentInfo.Quality.Revision.IsRepack = true;
            _episodes.First().EpisodeFileId = 1;
            _episodes.First().EpisodeFile = Builder<EpisodeFile>.CreateNew()
                                                                .With(e => e.Quality = new QualityModel(Quality.SDTV))
                                                                .With(e => e.ReleaseGroup = "Sonarr")
                                                                .Build();

            var remoteContent = Builder<RemoteContent>.CreateNew()
                                                      .With(e => e.ParsedContentInfo = _parsedContentInfo)
                                                      .With(e => e.Contents = _episodes)
                                                      .Build();

            Subject.IsSatisfiedBy(remoteContent, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_when_repack_but_auto_download_repacks_is_true()
        {
            Mocker.GetMock<IConfigService>()
            .Setup(s => s.DownloadPropersAndRepacks)
            .Returns(ProperDownloadTypes.PreferAndUpgrade);

            _parsedContentInfo.Quality.Revision.IsRepack = true;
            _episodes.First().EpisodeFileId = 1;
            _episodes.First().EpisodeFile = Builder<EpisodeFile>.CreateNew()
                                                                .With(e => e.Quality = new QualityModel(Quality.SDTV))
                                                                .With(e => e.ReleaseGroup = "Sonarr")
                                                                .Build();

            var remoteContent = Builder<RemoteContent>.CreateNew()
                                                      .With(e => e.ParsedContentInfo = _parsedContentInfo)
                                                      .With(e => e.Contents = _episodes)
                                                      .Build();

            Subject.IsSatisfiedBy(remoteContent, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_false_when_repack_but_auto_download_repacks_is_false()
        {
            Mocker.GetMock<IConfigService>()
            .Setup(s => s.DownloadPropersAndRepacks)
            .Returns(ProperDownloadTypes.DoNotUpgrade);

            _parsedContentInfo.Quality.Revision.IsRepack = true;
            _episodes.First().EpisodeFileId = 1;
            _episodes.First().EpisodeFile = Builder<EpisodeFile>.CreateNew()
                                                                .With(e => e.Quality = new QualityModel(Quality.SDTV))
                                                                .With(e => e.ReleaseGroup = "Sonarr")
                                                                .Build();

            var remoteContent = Builder<RemoteContent>.CreateNew()
                                                      .With(e => e.ParsedContentInfo = _parsedContentInfo)
                                                      .With(e => e.Contents = _episodes)
                                                      .Build();

            Subject.IsSatisfiedBy(remoteContent, new()).Accepted.Should().BeFalse();
        }
    }
}
