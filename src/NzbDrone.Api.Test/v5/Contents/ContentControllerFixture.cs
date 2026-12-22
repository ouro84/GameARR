using System.Collections.Generic;
using FluentAssertions;
using Microsoft.AspNetCore.Http.HttpResults;
using NUnit.Framework;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;
using Sonarr.Api.V5.Contents;

namespace NzbDrone.Api.Test.v5.Contents
{
    [TestFixture]
    public class ContentControllerFixture : TestBase<ContentController>
    {
        private Content _content;

        [SetUp]
        public void Setup()
        {
            _content = new Content
            {
                Id = 1,
                GameId = 1,
                EpisodeFileId = 2,
                EpisodeFile = new LazyLoaded<EpisodeFile>(null),
                Game = new Game { Id = 1 }
            };
        }

        [Test]
        public void should_return_contents_without_file_when_content_file_was_deleted()
        {
            Mocker.GetMock<IContentService>()
                  .Setup(s => s.GetContentByGame(1))
                  .Returns(new List<Content> { _content });

            var result = Subject.GetContents(1, null, new List<int>(), null, new[] { ContentSubresource.ContentFile });

            var contents = result.Result.Should().BeOfType<Ok<List<ContentResource>>>().Subject.Value;
            contents.Should().ContainSingle().Which.ContentFile.Should().BeNull();
        }

        [Test]
        public void should_return_content_without_file_when_content_file_was_deleted()
        {
            Mocker.GetMock<IContentService>()
                  .Setup(s => s.GetContent(1))
                  .Returns(_content);

            var result = Subject.GetResourceByIdWithErrorHandler(1);

            result.Result.Should().BeOfType<Ok<ContentResource>>().Subject.Value.ContentFile.Should().BeNull();
        }
    }
}
