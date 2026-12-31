using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using NUnit.Framework;
using NzbDrone.Test.Common;
using IgdbRequest = NzbDrone.Common.Http.HttpRequest;

namespace NzbDrone.Integration.Test.Fakes
{
    // Answers in place of Twitch, IGDB and a Torznab indexer. It is also the proxy of the
    // application, so that a request to any other service ends here instead of on the Internet.
    public sealed class FakeServices : IDisposable
    {
        private const string TokenPath = "/oauth2/token";
        private const string GamesPath = "/v4/games";
        private const string IndexerPath = "/api";
        private const string DownloadPath = "/download";

        // The application asks these hosts by itself, and does without them when it cannot reach them
        private static readonly string[] UnreachableHosts =
        [
            "images.igdb.com:443", // The covers IGDB names
            "services.sonarr.tv:443" // The update check, on a build older than two weeks
        ];

        private static readonly XNamespace Torznab = "http://torznab.com/schemas/2015/feed";

        private readonly WebApplication _server;
        private readonly FakeIgdb _igdb = new();
        private readonly ConcurrentQueue<string> _unexpectedRequests = new();

        public FakeServices()
        {
            var builder = WebApplication.CreateEmptyBuilder(new WebApplicationOptions());
            builder.WebHost.UseKestrelCore().ConfigureKestrel(o => o.Listen(IPAddress.Loopback, 0));

            _server = builder.Build();
            _server.Run(Answer);
            _server.StartAsync().GetAwaiter().GetResult();

            Url = _server.Urls.Single();
        }

        public string Url { get; }

        public List<FakeRelease> Releases { get; } = new();

        public IReadOnlyCollection<string> UnexpectedRequests => _unexpectedRequests;

        public Dictionary<string, string> Environment => new()
        {
            // Never the keys of the developer
            { "IGDB_CLIENT_ID", string.Empty },
            { "IGDB_CLIENT_SECRET", string.Empty },
            { "IGDB_TOKEN_URL", Url + TokenPath },
            { "IGDB_GAMES_URL", Url + GamesPath },
            { "HTTP_PROXY", Url },
            { "HTTPS_PROXY", Url },
            { "NO_PROXY", "127.0.0.1,localhost" }
        };

        public void AddIgdbEntries(params string[] files)
        {
            lock (_igdb)
            {
                foreach (var file in files)
                {
                    _igdb.AddEntries(ReadIgdbAnswer(file));
                }
            }
        }

        public void SetIgdbSearchResults(string file)
        {
            lock (_igdb)
            {
                _igdb.SetSearchResults(ReadIgdbAnswer(file));
            }
        }

        public void Dispose()
        {
            _server.StopAsync().GetAwaiter().GetResult();
            _server.DisposeAsync().AsTask().GetAwaiter().GetResult();
        }

        // Recorded by Sonarr.Core.Test, which builds into the same folder
        private static string ReadIgdbAnswer(string file)
        {
            return File.ReadAllText(Path.Combine(TestContext.CurrentContext.TestDirectory, "Files", "Igdb", file));
        }

        private Task Answer(HttpContext context)
        {
            var target = context.Features.Get<IHttpRequestFeature>().RawTarget;

            if (UnreachableHosts.Contains(target))
            {
                context.Response.StatusCode = StatusCodes.Status502BadGateway;

                return Task.CompletedTask;
            }

            // A request sent to a proxy names its host
            var path = target.StartsWith('/') ? context.Request.Path.Value : null;

            return (context.Request.Method, path) switch
            {
                ("POST", TokenPath) => AnswerIgdb(context, FakeIgdb.TokenUrl),
                ("POST", GamesPath) => AnswerIgdb(context, FakeIgdb.GamesUrl),
                ("GET", IndexerPath) when context.Request.Query["t"] == "caps" => AnswerXml(context, GetCapabilities()),
                ("GET", IndexerPath) when context.Request.Query["t"] == "search" => AnswerXml(context, GetFeed(context.Request.Query["q"])),
                ("GET", DownloadPath) => AnswerTorrent(context),
                _ => RefuseUnexpected(context, target)
            };
        }

        private Task RefuseUnexpected(HttpContext context, string target)
        {
            var message = $"{context.Request.Method} {target}";

            _unexpectedRequests.Enqueue(message);
            context.Response.StatusCode = StatusCodes.Status501NotImplemented;

            return context.Response.WriteAsync($"Unexpected request: {message}");
        }

        private async Task AnswerIgdb(HttpContext context, string url)
        {
            using var body = new MemoryStream();
            await context.Request.Body.CopyToAsync(body);

            var request = new IgdbRequest(url) { ContentData = body.ToArray() };
            NzbDrone.Common.Http.HttpResponse response;

            lock (_igdb)
            {
                response = _igdb.GetResponseAsync(request, new CookieContainer()).GetAwaiter().GetResult();
            }

            context.Response.StatusCode = (int)response.StatusCode;
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsync(response.Content);
        }

        private static Task AnswerXml(HttpContext context, XElement content)
        {
            context.Response.ContentType = "application/xml; charset=utf-8";

            return context.Response.WriteAsync(content.ToString());
        }

        private static XElement GetCapabilities()
        {
            return new XElement("caps",
                new XElement("limits", new XAttribute("default", 100), new XAttribute("max", 100)),
                new XElement("searching",
                    new XElement("search", new XAttribute("available", "yes"), new XAttribute("supportedParams", "q"))));
        }

        private XElement GetFeed(string query)
        {
            var words = (query ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var found = Releases.Where(r => words.All(w => r.Title.Contains(w, StringComparison.OrdinalIgnoreCase)));

            return new XElement("rss",
                new XAttribute(XNamespace.Xmlns + "torznab", Torznab),
                new XElement("channel", found.Select(GetItem)));
        }

        private XElement GetItem(FakeRelease release)
        {
            var url = $"{Url}{DownloadPath}?title={Uri.EscapeDataString(release.Title)}";

            return new XElement("item",
                new XElement("title", release.Title),
                new XElement("guid", url),
                new XElement("pubDate", DateTime.UtcNow.AddDays(-1).ToString("R")),
                new XElement("enclosure", new XAttribute("url", url), new XAttribute("length", release.Size), new XAttribute("type", "application/x-bittorrent")),
                release.Categories.Select(c => GetAttribute("category", c)),
                GetAttribute("seeders", 10),
                GetAttribute("peers", 12));
        }

        private static XElement GetAttribute(string name, int value)
        {
            return new XElement(Torznab + "attr", new XAttribute("name", name), new XAttribute("value", value));
        }

        private static async Task AnswerTorrent(HttpContext context)
        {
            const int length = 16384;

            var name = $"{context.Request.Query["title"]}.iso";
            var hash = new string('0', 20);

            context.Response.ContentType = "application/x-bittorrent";
            await context.Response.Body.WriteAsync(Encoding.UTF8.GetBytes(
                $"d4:infod6:lengthi{length}e4:name{Encoding.UTF8.GetByteCount(name)}:{name}12:piece lengthi{length}e6:pieces20:{hash}ee"));
        }
    }
}
