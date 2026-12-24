using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Indexers.Nyaa;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.IndexerTests.NyaaTests
{
    public class NyaaRequestGeneratorFixture : CoreTest<NyaaRequestGenerator>
    {
        private PortSearchCriteria _portSearchCriteria;
        private SingleContentSearchCriteria _singleContentSearchCriteria;

        [SetUp]
        public void SetUp()
        {
            Subject.Settings = new NyaaSettings()
            {
                BaseUrl = "http://127.0.0.1:1234/",
            };

            _portSearchCriteria = new PortSearchCriteria()
            {
                SceneTitles = new List<string>() { "Naruto Shippuuden" },
                PlatformId = 1,
            };

            _singleContentSearchCriteria = new SingleContentSearchCriteria()
            {
                SceneTitles = new List<string>() { "Naruto Shippuuden" },
                PlatformId = 1,
                ContentNumber = 9
            };
        }

        [Test]
        public void should_search_port()
        {
            var results = Subject.GetSearchRequests(_portSearchCriteria);

            results.GetAllTiers().Should().HaveCount(1);

            var page = results.GetAllTiers().First().First();

            page.Url.FullUri.Should().Contain("term=Naruto+Shippuuden+s01");
        }

        [Test]
        public void should_search_single_content()
        {
            var results = Subject.GetSearchRequests(_singleContentSearchCriteria);

            results.GetAllTiers().Should().HaveCount(1);

            var page = results.GetAllTiers().First().First();

            page.Url.FullUri.Should().Contain("term=Naruto+Shippuuden+s01e09");
        }
    }
}
