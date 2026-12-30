using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Http;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.Indexers.Newznab;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.IndexerTests.NewznabTests
{
    public class NewznabRequestGeneratorFixture : CoreTest<NewznabRequestGenerator>
    {
        private SingleContentSearchCriteria _singleContentSearchCriteria;
        private PortSearchCriteria _portSearchCriteria;
        private NewznabCapabilities _capabilities;

        [SetUp]
        public void SetUp()
        {
            Subject.Definition = new IndexerDefinition
            {
                Name = "Newznab"
            };

            Subject.Settings = new NewznabSettings()
            {
                BaseUrl = "http://127.0.0.1:1234/",
                ApiKey = "abcd",
            };

            _singleContentSearchCriteria = new SingleContentSearchCriteria
            {
                Game = new Tv.Game { TvRageId = 10, TvdbId = 20, TvMazeId = 30, ImdbId = "t40", TmdbId = 50 },
                SceneTitles = new List<string> { "Monkey Island" },
                PlatformId = 1,
                ContentNumber = 2
            };

            _portSearchCriteria = new PortSearchCriteria
            {
                Game = new Tv.Game { TvRageId = 10, TvdbId = 20, TvMazeId = 30, ImdbId = "t40", TmdbId = 50 },
                SceneTitles = new List<string> { "Monkey Island" },
                PlatformId = 1,
            };

            _capabilities = new NewznabCapabilities();

            Mocker.GetMock<INewznabCapabilitiesProvider>()
                .Setup(v => v.GetCapabilities(It.IsAny<NewznabSettings>()))
                .Returns(() => _capabilities);
        }

        private List<IndexerRequest> FirstPages(IndexerPageableRequestChain chain)
        {
            return chain.GetAllTiers().Select(v => v.First()).ToList();
        }

        [Test]
        public void should_get_recent_releases_of_game_categories_without_query()
        {
            var page = FirstPages(Subject.GetRecentRequests()).Should().ContainSingle().Subject;

            page.Url.FullUri.Should().Be("http://127.0.0.1:1234/api?t=search&cat=1000,4000&extended=1&apikey=abcd&offset=0&limit=100");
        }

        [Test]
        public void should_search_game_title_in_game_categories()
        {
            var page = FirstPages(Subject.GetSearchRequests(_singleContentSearchCriteria)).Should().ContainSingle().Subject;

            page.Url.FullUri.Should().Be("http://127.0.0.1:1234/api?t=search&cat=1000,4000&extended=1&apikey=abcd&offset=0&limit=100&q=Monkey%20Island");
        }

        [Test]
        public void should_send_same_request_for_content_and_port()
        {
            var content = FirstPages(Subject.GetSearchRequests(_singleContentSearchCriteria));
            var port = FirstPages(Subject.GetSearchRequests(_portSearchCriteria));

            port.Select(v => v.Url.FullUri).Should().Equal(content.Select(v => v.Url.FullUri));
        }

        [Test]
        public void should_not_have_duplicate_categories()
        {
            Subject.Settings.Categories = new[] { 1, 2, 2, 3 };

            var page = FirstPages(Subject.GetRecentRequests()).Single();

            page.Url.FullUri.Should().Contain("&cat=1,2,3&");
        }

        [TestCase("Ratchet & Clank", "Ratchet%20and%20Clank")]
        [TestCase("Marvel's Spider-Man: Miles Morales", "Marvels%20Spider%20Man%20Miles%20Morales")]
        [TestCase("Pok\u00E9mon Snap", "Pokemon%20Snap")]
        public void should_send_clean_title_to_sphinx_indexer(string title, string expected)
        {
            _capabilities.TextSearchEngine = "sphinx";
            _singleContentSearchCriteria.SceneTitles = new List<string> { title };

            var page = FirstPages(Subject.GetSearchRequests(_singleContentSearchCriteria)).Should().ContainSingle().Subject;

            page.Url.FullUri.Should().EndWith("&q=" + expected);
        }

        [TestCase("Ratchet & Clank", "Ratchet%20%26%20Clank")]
        [TestCase("Persona 5 +#?=", "Persona%205%20%2B%23%3F%3D")]
        public void should_send_raw_title_once_to_raw_indexer(string title, string expected)
        {
            _capabilities.TextSearchEngine = "raw";
            _singleContentSearchCriteria.SceneTitles = new List<string> { title, title };

            var page = FirstPages(Subject.GetSearchRequests(_singleContentSearchCriteria)).Should().ContainSingle().Subject;

            page.Url.FullUri.Should().EndWith("&q=" + expected);
        }

        [Test]
        public void should_not_search_if_search_is_not_available()
        {
            _capabilities.SupportedSearchParameters = null;

            FirstPages(Subject.GetSearchRequests(_singleContentSearchCriteria)).Should().BeEmpty();
            FirstPages(Subject.GetRecentRequests()).Should().BeEmpty();
        }

        [Test]
        public void should_not_search_by_title_if_query_is_not_supported()
        {
            _capabilities.SupportedSearchParameters = new[] { "cat" };

            FirstPages(Subject.GetSearchRequests(_singleContentSearchCriteria)).Should().BeEmpty();
        }

        [TestCase("available=\"yes\"")]
        [TestCase("available=\"no\"")]
        public void should_search_with_real_capabilities_without_game_search_type(string tvSearchAvailability)
        {
            var caps = ReadAllText("Files/Indexers/Torznab/torznab_game_caps.xml")
                .Replace("<tv-search available=\"yes\"", "<tv-search " + tvSearchAvailability);

            Mocker.GetMock<IHttpClient>()
                .Setup(o => o.Get(It.IsAny<HttpRequest>()))
                .Returns<HttpRequest>(r => new HttpResponse(r, new HttpHeader(), caps));

            _capabilities = Mocker.Resolve<NewznabCapabilitiesProvider>().GetCapabilities(Subject.Settings);

            var page = FirstPages(Subject.GetSearchRequests(_singleContentSearchCriteria)).Should().ContainSingle().Subject;

            page.Url.FullUri.Should().Contain("?t=search&cat=1000,4000&");
            page.Url.FullUri.Should().EndWith("&q=Monkey%20Island");
        }

        [Test]
        public void should_return_subsequent_pages()
        {
            var pages = Subject.GetSearchRequests(_singleContentSearchCriteria).GetAllTiers().First().Take(3).ToList();

            pages[0].Url.FullUri.Should().Contain("&offset=0&");
            pages[1].Url.FullUri.Should().Contain("&offset=100&");
            pages[2].Url.FullUri.Should().Contain("&offset=200&");
        }

        [Test]
        public void should_not_get_unlimited_pages()
        {
            var pages = Subject.GetSearchRequests(_singleContentSearchCriteria).GetAllTiers().First().Take(500).ToList();

            pages.Count.Should().BeLessThan(500);
        }
    }
}
