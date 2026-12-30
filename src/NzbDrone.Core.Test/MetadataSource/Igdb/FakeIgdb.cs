using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using NzbDrone.Common.Http;
using NzbDrone.Common.Http.Dispatchers;

namespace NzbDrone.Core.Test.MetadataSource.Igdb
{
    // Stands in for Twitch and IGDB below HttpClient. The entries come from recorded IGDB
    // answers; the fake only applies the filters of the query to them.
    public class FakeIgdb : IHttpDispatcher
    {
        public const string TokenUrl = "https://id.twitch.tv/oauth2/token";
        public const string GamesUrl = "https://api.igdb.com/v4/games";

        private readonly Dictionary<int, JObject> _entries = new();
        private readonly List<JObject> _searchResults = new();

        public List<HttpRequest> TokenRequests { get; } = new();
        public List<HttpRequest> GameRequests { get; } = new();
        public List<string> Queries => GameRequests.Select(r => Encoding.UTF8.GetString(r.ContentData)).ToList();

        public Func<int, (HttpStatusCode Status, string Content)> TokenAnswer { get; set; } =
            count => (HttpStatusCode.OK, $"{{\"access_token\":\"{TokenNumber(count)}\",\"expires_in\":5184000,\"token_type\":\"bearer\"}}");

        // Null leaves the answer to the recorded entries
        public Func<int, (HttpStatusCode Status, string Content)?> GameAnswer { get; set; } = _ => null;

        public static string TokenNumber(int count) => $"accesstoken{count}";

        public void AddEntries(string json)
        {
            foreach (var entry in JArray.Parse(json).Cast<JObject>())
            {
                _entries[entry.Value<int>("id")] = entry;
            }
        }

        public void SetSearchResults(string json)
        {
            AddEntries(json);
            _searchResults.Clear();
            _searchResults.AddRange(JArray.Parse(json).Select(e => _entries[e.Value<int>("id")]));
        }

        public JObject Entry(int id) => _entries[id];

        public void KeepSearchResults(params int[] ids)
        {
            _searchResults.RemoveAll(e => !ids.Contains(e.Value<int>("id")));
        }

        public void AddSearchResult(int id)
        {
            _searchResults.Add(_entries[id]);
        }

        public Task<HttpResponse> GetResponseAsync(HttpRequest request, CookieContainer cookies, CancellationToken cancellationToken = default)
        {
            var (status, content) = request.Url.FullUri switch
            {
                TokenUrl => AnswerToken(request),
                GamesUrl => AnswerGames(request),
                _ => throw new InvalidOperationException($"Unexpected request to {request.Url}")
            };

            return Task.FromResult(new HttpResponse(request, new HttpHeader { ContentType = "application/json" }, content, status));
        }

        private (HttpStatusCode Status, string Content) AnswerToken(HttpRequest request)
        {
            TokenRequests.Add(request);

            return TokenAnswer(TokenRequests.Count);
        }

        private (HttpStatusCode Status, string Content) AnswerGames(HttpRequest request)
        {
            GameRequests.Add(request);

            return GameAnswer(GameRequests.Count) ?? (HttpStatusCode.OK, new JArray(Select(Queries.Last())).ToString());
        }

        private IEnumerable<JObject> Select(string query)
        {
            var entries = Regex.IsMatch(query, "search \"") ? _searchResults : _entries.Values.AsEnumerable();
            var ids = ReadFilter(query, "id");
            var parents = ReadFilter(query, "parent_game");
            var types = ReadFilter(query, "game_type");

            return entries.Where(e => ids == null || ids.Contains(e.Value<int>("id")))
                          .Where(e => parents == null || parents.Contains(e.Value<int?>("parent_game") ?? 0))
                          .Where(e => types == null || types.Contains(e["game_type"].Value<int>("id")))
                          .ToList();
        }

        private static List<int> ReadFilter(string query, string field)
        {
            var match = Regex.Match(query, $@"(?:where|&) {field} = \((?<values>[\d,]+)\)");

            return match.Success ? match.Groups["values"].Value.Split(',').Select(int.Parse).ToList() : null;
        }
    }
}
