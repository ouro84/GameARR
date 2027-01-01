using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Download;
using NzbDrone.Core.Download.Clients.Flood;
using NzbDrone.Core.ThingiProvider;

namespace NzbDrone.Core.Test.Download.DownloadClientTests
{
    [TestFixture]
    public class DownloadClientDefaultsFixture
    {
        private static IEnumerable<Type> SettingsWithACategory()
        {
            return typeof(IDownloadClient).Assembly.GetTypes()
                .Where(t => t.IsClass && !t.IsAbstract && typeof(IProviderConfig).IsAssignableFrom(t))
                .Where(t => t.Namespace!.StartsWith("NzbDrone.Core.Download.Clients") && t.GetProperty("Category") != null);
        }

        // Sonarr uses tv-sonarr, sonarr, sonarr-tv, tv and TV Shows: with the same one, each application would take the
        // downloads of the other. Three clients have no default category, in both applications.
        [TestCaseSource(nameof(SettingsWithACategory))]
        public void should_not_share_the_default_category_of_sonarr(Type settingsType)
        {
            var category = (string)settingsType.GetProperty("Category")!.GetValue(Activator.CreateInstance(settingsType));

            (category ?? "gamearr").Should().Be("gamearr");
        }

        [Test]
        public void should_not_share_the_default_tags_of_sonarr()
        {
            new FloodSettings().Tags.Should().Equal("gamearr");
        }
    }
}
