using System.IO;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Common.EnvironmentInfo;

namespace NzbDrone.Common.Test.EnvironmentInfo
{
    [TestFixture]
    public class AppFolderInfoFixture
    {
        // Only reads the path: the folder is the real one of the machine
        [Test]
        public void should_not_share_the_default_data_folder_of_sonarr()
        {
            Path.GetFileName(new AppFolderInfo(new StartupContext()).AppDataFolder).Should().Be("GameARR");
        }
    }
}
