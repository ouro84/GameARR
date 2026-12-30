using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Indexers;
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
                SceneTitles = new List<string>() { "Ni no Kuni & Co" },
                PlatformId = 1,
            };

            _singleContentSearchCriteria = new SingleContentSearchCriteria()
            {
                SceneTitles = new List<string>() { "Ni no Kuni & Co" },
                PlatformId = 1,
                ContentNumber = 9
            };
        }

        private static List<string> Urls(IndexerPageableRequestChain chain)
        {
            return chain.GetAllTiers().SelectMany(v => v).Select(v => v.Url.FullUri).ToList();
        }

        [Test]
        public void should_get_recent_releases_of_games_category()
        {
            Urls(Subject.GetRecentRequests()).Should().Equal("http://127.0.0.1:1234/?page=rss&cats=6_2&filter=1");
        }

        [Test]
        public void should_search_game_title_once_for_content_and_port()
        {
            var expected = "http://127.0.0.1:1234/?page=rss&cats=6_2&filter=1&term=Ni%20no%20Kuni%20%26%20Co";

            Urls(Subject.GetSearchRequests(_singleContentSearchCriteria)).Should().Equal(expected);
            Urls(Subject.GetSearchRequests(_portSearchCriteria)).Should().Equal(expected);
        }

        [Test]
        public void should_search_each_title_once()
        {
            _portSearchCriteria.SceneTitles = new List<string> { "Okami", "Okami" };

            Urls(Subject.GetSearchRequests(_portSearchCriteria)).Should().ContainSingle();
        }
    }
}
