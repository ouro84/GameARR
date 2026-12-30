using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Processes;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.Notifications;
using NzbDrone.Core.Notifications.CustomScript;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Tags;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class ImportScriptServiceFixture : CoreTest<ImportScriptService>
    {
        private readonly string _sourcePath = @"C:\Downloads\file.mkv".AsOsAgnostic();
        private readonly string _destinationPath = @"C:\Games\Game Title\file.mkv".AsOsAgnostic();

        private Game _game;
        private LocalContent _localContent;
        private ContentFile _contentFile;
        private StringDictionary _variables;

        [SetUp]
        public void Setup()
        {
            _game = Builder<Game>.CreateNew()
                .With(g => g.Path = @"C:\Games\Game Title".AsOsAgnostic())
                .With(g => g.OriginalLanguage = Language.English)
                .With(g => g.Genres = new List<string> { "Action", "Puzzle" })
                .Build();

            var contents = new List<Content>
            {
                new Content { Id = 5, PlatformId = 2, ContentNumber = 3, Title = "First Content", Overview = "First Overview" },
                new Content { Id = 6, PlatformId = 2, ContentNumber = 4, Title = "Second Content", Overview = "Second Overview" }
            };

            var mediaInfo = new MediaInfoModel
            {
                VideoFormat = "h264",
                Height = 1080,
                Width = 1920,
                AudioStreams = new List<MediaInfoAudioStreamModel> { new() { Format = "aac", Language = "eng" } },
                SubtitleStreams = new List<MediaInfoSubtitleStreamModel> { new() { Language = "fre" } }
            };

            _localContent = new LocalContent
            {
                Game = _game,
                Contents = contents,
                Quality = new QualityModel(Quality.Bluray1080p),
                ReleaseGroup = "Group",
                SceneName = "Scene.Name",
                MediaInfo = mediaInfo,
                CustomFormatScore = 10,
                OldFiles = new List<DeletedContentFile>()
            };

            _contentFile = new ContentFile
            {
                Id = 7,
                PlatformId = 2,
                RelativePath = "file.mkv",
                Quality = _localContent.Quality,
                MediaInfo = mediaInfo,
                Contents = contents
            };

            Mocker.GetMock<IConfigService>()
                .SetupGet(s => s.UseScriptImport)
                .Returns(true);

            Mocker.GetMock<ITagRepository>()
                .Setup(s => s.GetTags(It.IsAny<HashSet<int>>()))
                .Returns(new List<Tag>());

            Mocker.GetMock<IProcessProvider>()
                .Setup(s => s.StartAndCapture(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<StringDictionary>()))
                .Callback<string, string, StringDictionary>((_, _, variables) => _variables = variables)
                .Returns(new ProcessOutput());
        }

        private StringDictionary ImportScriptVariables()
        {
            Subject.TryImport(_sourcePath, _destinationPath, _localContent, _contentFile, TransferMode.Move)
                .Should().Be(ScriptImportDecision.MoveComplete);

            return _variables;
        }

        [Test]
        public void should_pass_game_and_content_file_variables()
        {
            var variables = ImportScriptVariables();

            variables["Sonarr_SourcePath"].Should().Be(_sourcePath);
            variables["Sonarr_DestinationPath"].Should().Be(_destinationPath);
            variables["Sonarr_TransferMode"].Should().Be("Move");
            variables["Sonarr_Game_Id"].Should().Be(_game.Id.ToString());
            variables["Sonarr_Game_Title"].Should().Be(_game.Title);
            variables["Sonarr_Game_IgdbId"].Should().Be(_game.IgdbId.ToString());
            variables["Sonarr_Game_Path"].Should().Be(_game.Path);
            variables["Sonarr_Game_Genres"].Should().Be("Action|Puzzle");
            variables["Sonarr_ContentFile_ContentCount"].Should().Be("2");
            variables["Sonarr_ContentFile_ContentIds"].Should().Be("5,6");
            variables["Sonarr_ContentFile_PlatformId"].Should().Be("2");
            variables["Sonarr_ContentFile_ContentNumbers"].Should().Be("3,4");
            variables["Sonarr_ContentFile_ContentTitles"].Should().Be("First Content|Second Content");
            variables["Sonarr_ContentFile_ContentOverviews"].Should().Be("First Overview|Second Overview");
            variables["Sonarr_ContentFile_Quality"].Should().Be("Bluray-1080p");
            variables["Sonarr_ContentFile_ReleaseGroup"].Should().Be("Group");
            variables["Sonarr_ContentFile_SceneName"].Should().Be("Scene.Name");
            variables["Sonarr_ContentFile_MediaInfo_Height"].Should().Be("1080");
            variables["Sonarr_ContentFile_CustomFormatScore"].Should().Be("10");
        }

        [Test]
        public void should_use_the_same_variable_names_as_the_custom_script()
        {
            var importNames = ImportScriptVariables().Keys.Cast<string>()
                .Where(n => n.StartsWith("sonarr_game_") || n.StartsWith("sonarr_contentfile_"))
                .ToList();

            var customScript = Mocker.Resolve<CustomScript>();

            customScript.Definition = new NotificationDefinition
            {
                Settings = new CustomScriptSettings { Path = "script.sh" }
            };

            customScript.OnDownload(new DownloadMessage
            {
                Game = _game,
                ContentInfo = _localContent,
                ContentFile = _contentFile,
                OldFiles = new List<DeletedContentFile>(),
                SourcePath = _sourcePath
            });

            importNames.Should().HaveCount(30);
            _variables.Keys.Cast<string>().Should().Contain(importNames);
        }
    }
}
