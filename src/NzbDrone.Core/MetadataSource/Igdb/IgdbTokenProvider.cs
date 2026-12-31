using System;
using System.Net;
using System.Net.Http;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Http;
using NzbDrone.Common.Options;
using NzbDrone.Common.Serializer;
using NzbDrone.Core.MetadataSource.Igdb.Resource;

namespace NzbDrone.Core.MetadataSource.Igdb;

public interface IIgdbTokenProvider
{
    string GetToken(IgdbKeys keys);
    void Discard(string token);

    // Asks Twitch for a token and drops it, without touching the one in use
    void Test(IgdbKeys keys);
}

public class IgdbTokenProvider : IIgdbTokenProvider
{
    private static readonly TimeSpan RenewalMargin = TimeSpan.FromMinutes(5);

    private readonly IgdbOptions _options;
    private readonly IHttpClient _httpClient;
    private readonly Logger _logger;
    private readonly object _lock = new();

    private string _token;
    private IgdbKeys _tokenKeys;
    private DateTime _renewAt;

    public IgdbTokenProvider(IOptions<IgdbOptions> options, IHttpClient httpClient, Logger logger)
    {
        _options = options.Value;
        _httpClient = httpClient;
        _logger = logger;
    }

    public string GetToken(IgdbKeys keys)
    {
        lock (_lock)
        {
            var isCurrent = _token != null &&
                            _tokenKeys.ClientId == keys.ClientId &&
                            _tokenKeys.ClientSecret == keys.ClientSecret &&
                            DateTime.UtcNow < _renewAt;

            if (!isCurrent)
            {
                _logger.Debug("Requesting an IGDB access token from Twitch");

                var resource = RequestToken(keys);

                _token = resource.AccessToken;
                _tokenKeys = keys;
                _renewAt = DateTime.UtcNow.AddSeconds(resource.ExpiresIn) - RenewalMargin;
            }

            return _token;
        }
    }

    public void Discard(string token)
    {
        lock (_lock)
        {
            // Another thread may already have replaced the refused token
            if (_token == token)
            {
                _token = null;
            }
        }
    }

    public void Test(IgdbKeys keys)
    {
        RequestToken(keys);
    }

    private IgdbTokenResource RequestToken(IgdbKeys keys)
    {
        var request = new HttpRequestBuilder(_options.TokenUrl)
            {
                // Errors are handled here, so that no exception carries the request body
                SuppressHttpError = true,

                // The builder copies the form, secret included, to the summary that HttpClient logs
                PostProcess = r => r.ContentSummary = null
            }
            .Post()
            .AddFormParameter("client_id", keys.ClientId)
            .AddFormParameter("client_secret", keys.ClientSecret)
            .AddFormParameter("grant_type", "client_credentials")
            .Build();

        var response = Send(request);
        var status = (int)response.StatusCode;

        if (status is >= 400 and < 500 && response.StatusCode != HttpStatusCode.TooManyRequests)
        {
            throw new IgdbKeysRefusedException(response.StatusCode);
        }

        if (response.StatusCode != HttpStatusCode.OK)
        {
            throw new IgdbException($"Unable to get an IGDB access token, Twitch answered HTTP {status}.");
        }

        return ReadToken(response.Content);
    }

    private HttpResponse Send(HttpRequest request)
    {
        try
        {
            return _httpClient.Post(request);
        }
        catch (Exception ex) when (ex is WebException or HttpRequestException)
        {
            throw new IgdbException("Unable to communicate with Twitch. {0}", ex, ex.Message);
        }
    }

    private static IgdbTokenResource ReadToken(string content)
    {
        IgdbTokenResource resource = null;

        try
        {
            resource = Json.Deserialize<IgdbTokenResource>(content);
        }
        catch (JsonException)
        {
            // Reported below without the exception: its message quotes the answer, hence the token
        }

        if (resource == null || resource.AccessToken.IsNullOrWhiteSpace())
        {
            throw new IgdbException("Unable to get an IGDB access token, the answer of Twitch is not readable.");
        }

        return resource;
    }
}
