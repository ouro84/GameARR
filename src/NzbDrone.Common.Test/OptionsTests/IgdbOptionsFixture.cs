using System.Collections.Generic;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using NUnit.Framework;
using NzbDrone.Common.Options;

namespace NzbDrone.Common.Test.OptionsTests
{
    [TestFixture]
    public class IgdbOptionsFixture
    {
        [Test]
        public void should_read_the_names_listed_in_the_env_example()
        {
            var configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string>
                {
                    { "IGDB_CLIENT_ID", "id" },
                    { "IGDB_CLIENT_SECRET", "secret" }
                })
                .Build();

            var options = configuration.Get<IgdbOptions>();

            options.ClientId.Should().Be("id");
            options.ClientSecret.Should().Be("secret");
        }
    }
}
