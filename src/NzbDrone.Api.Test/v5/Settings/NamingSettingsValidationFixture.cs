using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;
using Sonarr.Api.V5.Settings;

namespace NzbDrone.Api.Test.v5.Settings;

[TestFixture]
public class NamingSettingsValidationFixture : TestBase<FileNameValidationService>
{
    // The form shows a validation failure under the field whose name matches PropertyName
    [Test]
    public void should_report_an_invalid_file_name_on_the_content_format_property()
    {
        var failure = Subject.ValidateStandardFilename(new SampleResult { FileName = "invalid", Episodes = [new Content { ContentNumber = 1 }] });

        failure.PropertyName.Should().Be(nameof(NamingSettingsResource.StandardContentFormat));
    }
}
