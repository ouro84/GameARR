using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.Indexers.FileList;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.IndexerTests.FileListTests
{
    [TestFixture]
    public class FileListRequestGeneratorFixture : CoreTest<FileListRequestGenerator>
    {
        private SingleContentSearchCriteria _singleContentSearchCriteria;
        private PortSearchCriteria _portSearchCriteria;

        [SetUp]
        public void SetUp()
        {
            Subject.Settings = new FileListSettings { Username = "someuser", Passkey = "somepass" };

            _singleContentSearchCriteria = new SingleContentSearchCriteria
            {
                Game = new Tv.Game { ImdbId = "tt0000040" },
                SceneTitles = new List<string> { "Ratchet & Clank" },
                PlatformId = 1,
                ContentNumber = 2
            };

            _portSearchCriteria = new PortSearchCriteria
            {
                Game = new Tv.Game { ImdbId = "tt0000040" },
                SceneTitles = new List<string> { "Ratchet & Clank" },
                PlatformId = 1
            };
        }

        private static List<string> Urls(IndexerPageableRequestChain chain)
        {
            return chain.GetAllTiers().SelectMany(v => v).Select(v => v.Url.FullUri).ToList();
        }

        [Test]
        public void should_get_recent_releases_of_game_categories()
        {
            Urls(Subject.GetRecentRequests()).Should().Equal("https://filelist.io/api.php?action=latest-torrents&category=9,10");
        }

        [Test]
        public void should_search_game_title_once_for_content_and_port()
        {
            var expected = "https://filelist.io/api.php?action=search-torrents&category=9,10&type=name&query=Ratchet%20%26%20Clank";

            Urls(Subject.GetSearchRequests(_singleContentSearchCriteria)).Should().Equal(expected);
            Urls(Subject.GetSearchRequests(_portSearchCriteria)).Should().Equal(expected);
        }

        [Test]
        public void should_search_each_title_once()
        {
            _portSearchCriteria.SceneTitles = new List<string> { "Monkey Island", "Monkey Island" };

            Urls(Subject.GetSearchRequests(_portSearchCriteria)).Should().ContainSingle();
        }
    }
}
