using System.Collections.Generic;
using System.Collections.Specialized;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Processes;
using NzbDrone.Core.Notifications;
using NzbDrone.Core.Notifications.CustomScript;
using NzbDrone.Core.Tags;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.NotificationTests.CustomScript
{
    [TestFixture]
    public class OnGameDeleteFixture : CoreTest<Notifications.CustomScript.CustomScript>
    {
        private Game _game;
        private StringDictionary _variables;

        [SetUp]
        public void Setup()
        {
            _game = new Game { Id = 1, Title = "Hades" };
            GivenPlatformFolders(@"C:\Games\pc".AsOsAgnostic());

            Subject.Definition = new NotificationDefinition { Settings = new CustomScriptSettings { Path = "script.sh" } };

            Mocker.GetMock<IProcessProvider>()
                .Setup(s => s.StartAndCapture(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<StringDictionary>()))
                .Callback<string, string, StringDictionary>((_, _, variables) => _variables = variables)
                .Returns(new ProcessOutput());
            Mocker.GetMock<ITagRepository>().Setup(s => s.GetTags(It.IsAny<HashSet<int>>())).Returns([]);
        }

        [Test]
        public void should_pass_the_elements_that_leave_the_disk()
        {
            Subject.OnGameDelete(new GameDeleteMessage(_game, [new() { PlatformId = 1, RelativePath = "Hades", IsFolder = true }, new() { PlatformId = 1, RelativePath = "Hades.iso" }], true));

            _variables["GameARR_EventType"].Should().Be("GameDelete");
            _variables["GameARR_DeletedRelativePaths"].Should().Be("Hades|Hades.iso");
            _variables["GameARR_DeletedPaths"].Should().Be(@"C:\Games\pc\Hades".AsOsAgnostic() + "|" + @"C:\Games\pc\Hades.iso".AsOsAgnostic());
        }

        [Test]
        public void should_not_pass_any_path_when_nothing_is_deleted()
        {
            Subject.OnGameDelete(new GameDeleteMessage(_game, [], false));

            _variables.ContainsKey("GameARR_DeletedPaths").Should().BeFalse();
            _variables.ContainsKey("GameARR_DeletedRelativePaths").Should().BeFalse();
        }
    }
}
