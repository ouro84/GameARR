using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Exceptions;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Platforms;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;
using Sonarr.Api.V5.ContentFiles;

namespace NzbDrone.Api.Test.v5.ContentFiles
{
    [TestFixture]
    public class ContentFileControllerFixture : TestBase<ContentFileController>
    {
        private static readonly string PlatformFolder = @"C:\Games\ps2".AsOsAgnostic();

        private List<Game> _games;
        private List<ContentFile> _files;

        [SetUp]
        public void Setup()
        {
            _games = [new() { Id = 1 }, new() { Id = 2 }];
            _files =
            [
                new() { Id = 1, GameId = 1, PlatformId = 6, RelativePath = "one.iso" },
                new() { Id = 2, GameId = 2, PlatformId = 6, RelativePath = "two.iso" },
                new() { Id = 3, GameId = 1, PlatformId = 6, RelativePath = "three.iso" }
            ];

            Mocker.GetMock<IPlatformService>().Setup(s => s.GetById(6)).Returns(new Platform { Id = 6 });
            Mocker.GetMock<IPlatformService>().Setup(s => s.GetFolders()).Returns([new PlatformFolder { PlatformId = 6, Path = PlatformFolder }]);
            Mocker.SetConstant<IPlatformPathService>(Mocker.Resolve<PlatformPathService>());
            Mocker.GetMock<IMediaFileService>().Setup(s => s.GetFiles(It.IsAny<IEnumerable<int>>())).Returns(_files);
            Mocker.GetMock<IGameService>().Setup(s => s.GetGame(It.IsAny<int>())).Returns<int>(GetGame);
        }

        private Game GetGame(int id)
        {
            return _games.Single(g => g.Id == id);
        }

        [Test]
        public void should_delete_each_file()
        {
            Subject.DeleteContentFiles(new ContentFileListResource { ContentFileIds = [1, 2, 3] });

            foreach (var file in _files)
            {
                Mocker.GetMock<IDeleteMediaFiles>().Verify(v => v.DeleteContentFile(file), Times.Once());
            }

            Mocker.GetMock<IDeleteMediaFiles>().VerifyNoOtherCalls();
        }

        [Test]
        public void should_delete_the_other_files_when_one_is_refused()
        {
            Mocker.GetMock<IDeleteMediaFiles>()
                  .Setup(s => s.DeleteContentFile(_files[0]))
                  .Throws(new NzbDroneClientException(HttpStatusCode.Conflict, "'one.iso' is not deleted: {0}", "reason"));

            var exception = Assert.Throws<NzbDroneClientException>(() => Subject.DeleteContentFiles(new ContentFileListResource { ContentFileIds = [1, 2, 3] }));

            exception.StatusCode.Should().Be(HttpStatusCode.Conflict);
            exception.Message.Should().Be("'one.iso' is not deleted: reason");
            Mocker.GetMock<IDeleteMediaFiles>().Verify(v => v.DeleteContentFile(_files[1]), Times.Once());
            Mocker.GetMock<IDeleteMediaFiles>().Verify(v => v.DeleteContentFile(_files[2]), Times.Once());
        }

        [Test]
        public void should_unlink_the_other_files_when_one_is_refused_and_delete_none()
        {
            Mocker.GetMock<IUserUnlinkedElementService>()
                  .Setup(s => s.Unlink(_files[0]))
                  .Throws(new NzbDroneClientException(HttpStatusCode.Conflict, "'one.iso' was not unlinked. {0}", "reason"));

            var exception = Assert.Throws<NzbDroneClientException>(() => Subject.UnlinkContentFiles(new ContentFileListResource { ContentFileIds = [1, 2, 3] }));

            exception.StatusCode.Should().Be(HttpStatusCode.Conflict);
            exception.Message.Should().Be("'one.iso' was not unlinked. reason");
            Mocker.GetMock<IUserUnlinkedElementService>().Verify(v => v.Unlink(_files[1]), Times.Once());
            Mocker.GetMock<IUserUnlinkedElementService>().Verify(v => v.Unlink(_files[2]), Times.Once());
            Mocker.GetMock<IDeleteMediaFiles>().VerifyNoOtherCalls();
        }

        [Test]
        public void should_give_each_updated_file_its_path_in_the_folder_of_its_platform()
        {
            var resources = _files.ConvertAll(f => new ContentFileResource { Id = f.Id });

            Subject.SetPropertiesBulk(resources).Value.Select(r => r.Path)
                .Should().Equal(_files.Select(f => Path.Combine(PlatformFolder, f.RelativePath)));
        }
    }
}
