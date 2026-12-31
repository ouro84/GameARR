using System.Collections.Generic;
using System.Net;
using RestSharp;
using Sonarr.Api.V5.Games;

namespace NzbDrone.Integration.Test.Client
{
    public class GameClient : ClientBase<GameResource>
    {
        public GameClient(IRestClient restClient, string apiKey)
            : base(restClient, apiKey)
        {
        }

        public List<GameResource> Lookup(string term)
        {
            return Get<List<GameResource>>(BuildLookup(term));
        }

        public string InvalidLookup(string term, HttpStatusCode statusCode)
        {
            return Execute(BuildLookup(term), statusCode);
        }

        private RestRequest BuildLookup(string term)
        {
            var request = BuildRequest("lookup");
            request.AddQueryParameter("term", term);

            return request;
        }
    }
}
