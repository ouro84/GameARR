using System.Collections.Generic;
using System.IO;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.ContentImport;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.ContentImport
{
    [TestFixture]
    public class GetSceneNameFixture : CoreTest
    {
        private LocalContent _localContent;
        private string _releaseName = "Lost.Soul.Aside.v1.103-RUNE";

        [SetUp]
        public void Setup()
        {
            var game = Builder<Game>.CreateNew()
                                        .With(e => e.QualityProfile = new QualityProfile { Items = Qualities.QualityFixture.GetDefaultQualities() })
                                        .With(s => s.Path = @"C:\Test\Games\Lost Soul Aside".AsOsAgnostic())
                                        .Build();

            var content = Builder<Content>.CreateNew()
                                          .Build();

            _localContent = new LocalContent
                            {
                                Game = game,
                                Contents = new List<Content> { content },
                                Path = Path.Combine(game.Path, "Lost Soul Aside.mkv"),
                                Quality = new QualityModel(Quality.Bluray720p),
                                ReleaseGroup = "DRONE"
                            };
        }

        private void GivenExistingFileOnDisk()
        {
            Mocker.GetMock<IMediaFileService>()
                  .Setup(s => s.GetFilesWithRelativePath(It.IsAny<int>(), It.IsAny<string>()))
                  .Returns(new List<ContentFile>());
        }

        [Test]
        public void should_use_download_client_item_title_as_scene_name()
        {
            _localContent.DownloadClientContentInfo = new ParsedContentInfo
                                                      {
                                                          ReleaseTitle = _releaseName
                                                      };

            SceneNameCalculator.GetSceneName(_localContent).Should()
                               .Be(_releaseName);
        }

        [Test]
        public void should_not_use_download_client_item_title_as_scene_name_if_there_are_other_video_files()
        {
            _localContent.OtherVideoFiles = true;
            _localContent.DownloadClientContentInfo = new ParsedContentInfo
                                                      {
                                                          ReleaseTitle = _releaseName
                                                      };

            _localContent.Path = Path.Combine(@"C:\Test\Unsorted", _releaseName, _releaseName)
                                     .AsOsAgnostic();

            SceneNameCalculator.GetSceneName(_localContent).Should()
                               .BeNull();
        }

        [Test]
        public void should_use_file_name_as_scenename_only_if_it_looks_like_scenename()
        {
            _localContent.Path = Path.Combine(@"C:\Test\Unsorted", _releaseName, _releaseName + ".mkv")
                                     .AsOsAgnostic();

            SceneNameCalculator.GetSceneName(_localContent).Should()
                               .Be(_releaseName);
        }

        [Test]
        public void should_not_use_file_name_as_scenename_if_it_doesnt_look_like_scenename()
        {
            _localContent.Path = Path.Combine(@"C:\Test\Unsorted", _releaseName, "aaaaa.mkv")
                                     .AsOsAgnostic();

            SceneNameCalculator.GetSceneName(_localContent).Should()
                               .BeNull();
        }

        [Test]
        public void should_use_folder_name_as_scenename_only_if_it_looks_like_scenename()
        {
            _localContent.FolderContentInfo = new ParsedContentInfo
                                              {
                                                  ReleaseTitle = _releaseName
                                              };

            SceneNameCalculator.GetSceneName(_localContent).Should()
                               .Be(_releaseName);
        }

        [Test]
        public void should_not_use_folder_name_as_scenename_if_it_doesnt_look_like_scenename()
        {
            _localContent.Path = Path.Combine(@"C:\Test\Unsorted", _releaseName, "aaaaa.mkv")
                                     .AsOsAgnostic();

            _localContent.FolderContentInfo = new ParsedContentInfo
                                              {
                                                  ReleaseTitle = "aaaaa"
                                              };

            SceneNameCalculator.GetSceneName(_localContent).Should()
                               .BeNull();
        }

        [Test]
        public void should_not_use_folder_name_as_scenename_if_there_are_other_video_files()
        {
            _localContent.OtherVideoFiles = true;
            _localContent.Path = Path.Combine(@"C:\Test\Unsorted", _releaseName, "aaaaa.mkv")
                                     .AsOsAgnostic();

            _localContent.FolderContentInfo = new ParsedContentInfo
                                              {
                                                  ReleaseTitle = _releaseName
                                              };

            SceneNameCalculator.GetSceneName(_localContent).Should()
                               .BeNull();
        }

        [TestCase(".mkv")]
        [TestCase(".par2")]
        [TestCase(".nzb")]
        public void should_remove_extension_from_nzb_title_for_scene_name(string extension)
        {
            _localContent.DownloadClientContentInfo = new ParsedContentInfo
                                                      {
                                                          ReleaseTitle = _releaseName + extension
                                                      };

            SceneNameCalculator.GetSceneName(_localContent).Should()
                               .Be(_releaseName);
        }
    }
}
