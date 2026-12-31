using System.Collections.Generic;
using System.Linq;
using RestSharp;
using Sonarr.Api.V5.Provider;

namespace NzbDrone.Integration.Test.Client
{
    public class ProviderClient<TResource> : ClientBase<TResource>
        where TResource : ProviderResource<TResource>, new()
    {
        public ProviderClient(IRestClient restClient, string apiKey)
            : base(restClient, apiKey)
        {
        }

        // The form of a new provider, as the interface gets it, with these fields filled in
        public TResource GetTemplate(string implementation, Dictionary<string, object> fields)
        {
            var template = Get<List<TResource>>(BuildRequest("schema")).Single(p => p.Implementation == implementation);

            template.Name = implementation;

            foreach (var (name, value) in fields)
            {
                template.Fields.Single(f => f.Name == name).Value = value;
            }

            return template;
        }
    }
}
