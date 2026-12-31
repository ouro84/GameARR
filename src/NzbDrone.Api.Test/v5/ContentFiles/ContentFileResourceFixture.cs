using System.IO;
using FluentAssertions;
using Moq;
using NLog;
using NUnit.Framework;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Platforms;
using NzbDrone.Core.Profiles.Preferences;
using NzbDrone.Core.Tv;
using Sonarr.Api.V5.ContentFiles;

namespace NzbDrone.Api.Test.v5.ContentFiles
{
    [TestFixture]
    public class ContentFileResourceFixture
    {
        [Test]
        public void should_broadcast_content_files_under_the_name_the_frontend_listens_to()
        {
            // SignalRListener.tsx dispatches on this name, which derives from the class name
            new ContentFileResource().ResourceName.Should().Be("contentfile");
        }

        [TestCase(true, false)]
        [TestCase(false, true)]
        public void should_compare_the_criteria_of_the_file_with_the_profile(bool isFrench, bool expected)
        {
            var profile = new PreferenceProfile
            {
                Languages =
                [
                    new() { Value = Language.French, Allowed = true },
                    new() { Value = Language.English, Allowed = true }
                ],
                UpgradeAllowed = true
            };

            var contentFile = new ContentFile
            {
                RelativePath = "Okami.iso",
                Criteria = new ReleaseCriteria { Languages = [isFrench ? Language.French : Language.English] }
            };

            var path = Path.Combine("ps2", "Okami.iso");
            var platformPathService = new Mock<IPlatformPathService>();
            platformPathService.Setup(s => s.TryGetPath(contentFile, out path)).Returns(true);

            var resource = contentFile.ToResource(new Game(), profile, new UpgradableSpecification(LogManager.GetCurrentClassLogger()), null, platformPathService.Object);

            resource.Path.Should().Be(path);
            resource.Criteria.Should().Be(contentFile.Criteria);
            resource.CutoffNotMet.Should().Be(expected);
        }
    }
}
