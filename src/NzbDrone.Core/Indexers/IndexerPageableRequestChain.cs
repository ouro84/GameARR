using System.Collections.Generic;

namespace NzbDrone.Core.Indexers
{
    public class IndexerPageableRequestChain
    {
        private readonly List<IndexerPageableRequest> _requests = new List<IndexerPageableRequest>();

        public IEnumerable<IndexerPageableRequest> GetAll()
        {
            return _requests;
        }

        public void Add(IEnumerable<IndexerRequest> request)
        {
            if (request == null)
            {
                return;
            }

            _requests.Add(new IndexerPageableRequest(request));
        }
    }
}
