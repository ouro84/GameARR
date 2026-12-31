using System;
using System.Collections.Generic;
using System.Net;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using NzbDrone.Common.Serializer;
using NzbDrone.Core.DecisionEngine;
using RestSharp;
using Sonarr.Api.V5.Release;

namespace NzbDrone.Integration.Test.Client
{
    public class ReleaseClient : ClientBase
    {
        private static readonly JsonSerializerSettings SerializerSettings = GetSerializerSettings();

        public ReleaseClient(IRestClient restClient, string apiKey)
            : base(restClient, apiKey, "release")
        {
        }

        public List<ReleaseResource> SearchPort(int gameId, int platformId)
        {
            var request = BuildRequest();
            request.AddQueryParameter("gameId", gameId.ToString());
            request.AddQueryParameter("platformId", platformId.ToString());

            return Search(request);
        }

        public List<ReleaseResource> SearchContent(int contentId)
        {
            var request = BuildRequest();
            request.AddQueryParameter("contentId", contentId.ToString());

            return Search(request);
        }

        public void Grab(ReleaseResource release)
        {
            var body = new ReleaseGrabResource { Guid = release.Release.Guid, IndexerId = release.Release.IndexerId };
            var request = BuildRequest();
            request.Method = Method.POST;
            request.AddParameter("application/json", body.ToJson(), ParameterType.RequestBody);

            Execute(request, HttpStatusCode.OK);
        }

        private List<ReleaseResource> Search(RestRequest request)
        {
            return JsonConvert.DeserializeObject<List<ReleaseResource>>(Execute(request, HttpStatusCode.OK), SerializerSettings);
        }

        // The API builds these two resources from a decision, they have no other constructor
        private static JsonSerializerSettings GetSerializerSettings()
        {
            var settings = Json.GetSerializerSettings();

            settings.Converters.Add(new ResourceConverter<ReleaseDecisionResource>(() => new ReleaseDecisionResource(new DownloadDecision(null))));
            settings.Converters.Add(new ResourceConverter<DownloadRejectionResource>(() => new DownloadRejectionResource(new DownloadRejection(DownloadRejectionReason.Unknown, null))));

            return settings;
        }

        private class ResourceConverter<TResource> : CustomCreationConverter<TResource>
        {
            private readonly Func<TResource> _create;

            public ResourceConverter(Func<TResource> create)
            {
                _create = create;
            }

            public override TResource Create(Type objectType)
            {
                return _create();
            }
        }
    }
}
