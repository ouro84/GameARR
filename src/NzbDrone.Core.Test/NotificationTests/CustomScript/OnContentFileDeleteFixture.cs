using System.Collections.Generic;
using System.Collections.Specialized;
using FizzWare.NBuilder;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Processes;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Notifications;
using NzbDrone.Core.Notifications.CustomScript;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Tags;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.NotificationTests.CustomScript
{
    [TestFixture]
    public class OnContentFileDeleteFixture : CoreTest<Notifications.CustomScript.CustomScript>
    {
        [Test]
        public void should_pass_game_and_content_file_variables()
        {
            GivenPlatformFolders(@"C:\Games\pc".AsOsAgnostic(), @"C:\Games\ps2".AsOsAgnostic());

            Subject.Definition = new NotificationDefinition
            {
                Settings = new CustomScriptSettings { Path = "script.sh" }
            };

            Mocker.GetMock<IProcessProvider>()
                .Setup(s => s.StartAndCapture(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<StringDictionary>()))
                .Returns(new ProcessOutput());

            Mocker.GetMock<ITagRepository>()
                .Setup(s => s.GetTags(It.IsAny<HashSet<int>>()))
                .Returns(new List<Tag>());

            var game = Builder<Game>.CreateNew()
                .With(g => g.Genres = new List<string>())
                .Build();

            var content = new Content { Id = 5, PlatformId = 2, ContentNumber = 3, Title = "Content Title" };

            var contentFile = new ContentFile
            {
                Id = 7,
                PlatformId = 2,
                RelativePath = "file.mkv",
                Criteria = new ReleaseCriteria { Regions = [Region.Europe], Formats = ["ISO"] },
                Contents = new List<Content> { content }
            };

            Subject.OnContentFileDelete(new ContentFileDeleteMessage { Game = game, ContentFile = contentFile });

            Mocker.GetMock<IProcessProvider>()
                .Verify(v => v.StartAndCapture(It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.Is<StringDictionary>(d =>
                        d["GameARR_EventType"] == "ContentFileDelete" &&
                        d["GameARR_Game_Id"] == game.Id.ToString() &&
                        d["GameARR_ContentFile_Id"] == "7" &&
                        d["GameARR_ContentFile_Path"] == @"C:\Games\ps2\file.mkv".AsOsAgnostic() &&
                        d["GameARR_ContentFile_ContentIds"] == "5" &&
                        d["GameARR_ContentFile_PlatformId"] == "2" &&
                        d["GameARR_ContentFile_ContentNumbers"] == "3" &&
                        d["GameARR_ContentFile_Criteria"] == "Europe, ISO")),
                    Times.Once());
        }
    }
}
