using System;
using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.MediaFiles.ContentImport;
using NzbDrone.Core.MediaFiles.ContentImport.Specifications;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.ContentImport.Specifications
{
    [TestFixture]
    public class ContentTitleSpecificationFixture : CoreTest<ContentTitleSpecification>
    {
        private Game _game;
        private LocalContent _localContent;

        [SetUp]
        public void Setup()
        {
            _game = Builder<Game>.CreateNew()
                                     .With(s => s.Path = @"C:\Test\TV\30 Rock".AsOsAgnostic())
                                     .Build();

            var contents = Builder<Content>.CreateListOfSize(1)
                                           .All()
                                           .With(e => e.PlatformId = 1)
                                           .With(e => e.ReleaseDate = DateTime.UtcNow)
                                           .Build()
                                           .ToList();

            _localContent = new LocalContent
                                {
                                    Path = @"C:\Test\Unsorted\30 Rock\30.rock.s01e01.avi".AsOsAgnostic(),
                                    Contents = contents,
                                    Game = _game
                                };

            Mocker.GetMock<IBuildFileNames>()
                  .Setup(s => s.RequiresEpisodeTitle(_game, contents))
                  .Returns(true);
        }

        [Test]
        public void should_reject_when_title_is_null()
        {
            _localContent.Contents.First().Title = null;

            Subject.IsSatisfiedBy(_localContent, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_reject_when_title_is_TBA()
        {
            _localContent.Contents.First().Title = "TBA";

            Subject.IsSatisfiedBy(_localContent, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_accept_when_file_is_in_game_folder()
        {
            _localContent.ExistingFile = true;
            _localContent.Contents.First().Title = "TBA";

            Subject.IsSatisfiedBy(_localContent, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_accept_when_did_not_air_recently_but_title_is_TBA()
        {
            _localContent.Contents.First().ReleaseDate = DateTime.UtcNow.AddDays(-7);
            _localContent.Contents.First().Title = "TBA";

            Subject.IsSatisfiedBy(_localContent, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_accept_when_content_title_is_not_required()
        {
            _localContent.Contents.First().Title = "TBA";

            Mocker.GetMock<IBuildFileNames>()
                  .Setup(s => s.RequiresEpisodeTitle(_game, _localContent.Contents))
                  .Returns(false);

            Subject.IsSatisfiedBy(_localContent, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_accept_when_content_title_is_never_required()
        {
            Mocker.GetMock<IConfigService>()
                  .Setup(s => s.ContentTitleRequired)
                  .Returns(EpisodeTitleRequiredType.Never);

            Subject.IsSatisfiedBy(_localContent, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_accept_if_content_title_is_required_for_bulk_port_releases_and_not_bulk_port()
        {
            Mocker.GetMock<IConfigService>()
                  .Setup(s => s.ContentTitleRequired)
                  .Returns(EpisodeTitleRequiredType.BulkSeasonReleases);

            Mocker.GetMock<IContentService>()
                  .Setup(s => s.GetContentsByPort(It.IsAny<int>(), It.IsAny<int>()))
                  .Returns(Builder<Content>.CreateListOfSize(5).BuildList());

            Subject.IsSatisfiedBy(_localContent, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_accept_if_content_title_is_required_for_bulk_port_releases()
        {
            Mocker.GetMock<IConfigService>()
                  .Setup(s => s.ContentTitleRequired)
                  .Returns(EpisodeTitleRequiredType.BulkSeasonReleases);

            Mocker.GetMock<IContentService>()
                  .Setup(s => s.GetContentsByPort(It.IsAny<int>(), It.IsAny<int>()))
                  .Returns(Builder<Content>.CreateListOfSize(5)
                                           .All()
                                           .With(e => e.ReleaseDate == _localContent.Contents.First().ReleaseDate)
                                           .BuildList());

            Subject.IsSatisfiedBy(_localContent, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_reject_if_content_title_is_required_for_bulk_port_releases_and_it_is_missing()
        {
            _localContent.Contents.First().Title = "TBA";

            Mocker.GetMock<IConfigService>()
                  .Setup(s => s.ContentTitleRequired)
                  .Returns(EpisodeTitleRequiredType.BulkSeasonReleases);

            Mocker.GetMock<IContentService>()
                  .Setup(s => s.GetContentsByPort(It.IsAny<int>(), It.IsAny<int>()))
                  .Returns(Builder<Content>.CreateListOfSize(5)
                                           .All()
                                           .With(e => e.ReleaseDate = _localContent.Contents.First().ReleaseDate)
                                           .BuildList());

            Subject.IsSatisfiedBy(_localContent, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_reject_if_content_title_is_required_for_bulk_port_releases_and_some_contents_do_not_have_release_date()
        {
            _localContent.Contents.First().Title = "TBA";

            Mocker.GetMock<IConfigService>()
                  .Setup(s => s.ContentTitleRequired)
                  .Returns(EpisodeTitleRequiredType.BulkSeasonReleases);

            Mocker.GetMock<IContentService>()
                  .Setup(s => s.GetContentsByPort(It.IsAny<int>(), It.IsAny<int>()))
                  .Returns(Builder<Content>.CreateListOfSize(5)
                                           .All()
                                           .With(e => e.Title  = "TBA")
                                           .With(e => e.ReleaseDate = null)
                                           .TheFirst(1)
                                           .With(e => e.ReleaseDate = _localContent.Contents.First().ReleaseDate)
                                           .BuildList());

            Subject.IsSatisfiedBy(_localContent, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_count_the_contents_of_the_port_for_bulk_port_releases()
        {
            var content = _localContent.Contents.First();
            content.GameId = 2;
            content.PlatformId = 6;
            content.ContentNumber = 1;
            content.Title = "TBA";

            Mocker.GetMock<IConfigService>()
                  .Setup(s => s.ContentTitleRequired)
                  .Returns(EpisodeTitleRequiredType.BulkSeasonReleases);

            Mocker.GetMock<IContentService>()
                  .Setup(s => s.GetContentsByPort(It.IsAny<int>(), It.IsAny<int>()))
                  .Returns(new List<Content>());

            Mocker.GetMock<IContentService>()
                  .Setup(s => s.GetContentsByPort(content.GameId, content.PlatformId))
                  .Returns(Builder<Content>.CreateListOfSize(5)
                                           .All()
                                           .With(e => e.ReleaseDate = content.ReleaseDate)
                                           .BuildList());

            Subject.IsSatisfiedBy(_localContent, null).Accepted.Should().BeFalse();
        }
    }
}
