using System.Collections.Generic;
using System.IO;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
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
        private List<Game> _games;
        private List<ContentFile> _files;

        [SetUp]
        public void Setup()
        {
            _games = [new() { Id = 1, Path = @"C:\Games\One".AsOsAgnostic() }, new() { Id = 2, Path = @"C:\Games\Two".AsOsAgnostic() }];
            _files =
            [
                new() { Id = 1, GameId = 1, PlatformId = 6, RelativePath = "one.iso" },
                new() { Id = 2, GameId = 2, PlatformId = 6, RelativePath = "two.iso" },
                new() { Id = 3, GameId = 1, PlatformId = 6, RelativePath = "three.iso" }
            ];

            Mocker.SetConstant<IPlatformPathService>(new PlatformPathService());
            Mocker.GetMock<IPlatformService>().Setup(s => s.GetById(6)).Returns(new Platform { Id = 6 });
            Mocker.GetMock<IMediaFileService>().Setup(s => s.GetFiles(It.IsAny<IEnumerable<int>>())).Returns(_files);
            Mocker.GetMock<IGameService>().Setup(s => s.GetGame(It.IsAny<int>())).Returns<int>(GetGame);
        }

        private Game GetGame(int id)
        {
            return _games.Single(g => g.Id == id);
        }

        [Test]
        public void should_delete_each_file_with_its_own_game()
        {
            Subject.DeleteContentFiles(new ContentFileListResource { ContentFileIds = [1, 2, 3] });

            foreach (var file in _files)
            {
                Mocker.GetMock<IDeleteMediaFiles>().Verify(v => v.DeleteContentFile(GetGame(file.GameId), file), Times.Once());
            }

            Mocker.GetMock<IDeleteMediaFiles>().VerifyNoOtherCalls();
        }

        [Test]
        public void should_give_each_updated_file_the_path_of_its_own_game()
        {
            var resources = _files.ConvertAll(f => new ContentFileResource { Id = f.Id });

            Subject.SetPropertiesBulk(resources).Value.Select(r => r.Path)
                .Should().Equal(_files.Select(f => Path.Combine(GetGame(f.GameId).Path, f.RelativePath)));
        }
    }
}
