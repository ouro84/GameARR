using FluentAssertions;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using NUnit.Framework;
using NzbDrone.Core.Authentication;
using NzbDrone.Core.Configuration;
using NzbDrone.Test.Common;
using Sonarr.Http.Authentication;

namespace Sonarr.Http.Test.Authentication
{
    [TestFixture]
    public class CookieNameFixture : TestBase
    {
        [TestCase(nameof(AuthenticationType.Forms), "GameARR-Sonarr-Auth")]
        [TestCase(CookieAuthenticationDefaults.AuthenticationScheme, "GameARR-Sonarr-OIDC")]
        public void should_not_share_the_cookie_of_sonarr(string scheme, string expected)
        {
            Mocker.GetMock<IConfigFileProvider>().SetupGet(c => c.InstanceName).Returns("Sonarr");

            var services = new ServiceCollection();

            services.AddLogging();
            services.AddDataProtection();
            services.AddSingleton(Mocker.GetMock<IConfigFileProvider>().Object);
            services.AddSingleton(Mocker.GetMock<IOidcBackchannelLogoutService>().Object);
            services.AddAppAuthentication();

            using var provider = services.BuildServiceProvider();

            provider.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>().Get(scheme).Cookie.Name.Should().Be(expected);
        }
    }
}
