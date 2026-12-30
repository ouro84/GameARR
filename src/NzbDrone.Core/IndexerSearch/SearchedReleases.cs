using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.IndexerSearch
{
    // Releases fetched by one search. Indexers are queried by title, so every port and content of
    // a game gets the same answer: ask each indexer once per title.
    public class SearchedReleases
    {
        private readonly ConcurrentDictionary<(int IndexerId, string Titles), IList<ReleaseInfo>> _releases = new();

        public async Task<IList<ReleaseInfo>> Fetch(IIndexer indexer, SearchCriteriaBase searchCriteria)
        {
            var key = (indexer.Definition.Id, string.Join('\n', searchCriteria.SceneTitles));

            if (!_releases.TryGetValue(key, out var releases))
            {
                releases = await indexer.Fetch(searchCriteria);
                _releases[key] = releases;
            }

            return releases;
        }
    }
}
