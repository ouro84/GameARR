using System.Collections.Generic;
using System.Net;
using RestSharp;
using Sonarr.Api.V5.History;

namespace NzbDrone.Integration.Test.Client
{
    public class HistoryClient : ClientBase
    {
        public HistoryClient(IRestClient restClient, string apiKey)
            : base(restClient, apiKey, "history")
        {
        }

        public List<HistoryResource> GetByGame(int gameId)
        {
            var request = BuildRequest("game");
            request.AddQueryParameter("gameId", gameId.ToString());

            return Execute<List<HistoryResource>>(request, HttpStatusCode.OK);
        }
    }
}
