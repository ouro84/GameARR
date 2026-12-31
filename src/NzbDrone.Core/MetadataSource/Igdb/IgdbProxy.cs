using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using Microsoft.Extensions.Options;
using NLog;
using NzbDrone.Common.Http;
using NzbDrone.Common.Options;
using NzbDrone.Core.Localization;
using NzbDrone.Core.MetadataSource.Igdb.Resource;

namespace NzbDrone.Core.MetadataSource.Igdb;

public interface IIgdbProxy
{
    List<IgdbGameResource> GetGames(string query);
}

public class IgdbProxy : IIgdbProxy
{
    // Four requests per second, for the whole application: HttpClient counts them per host
    private static readonly TimeSpan RateLimit = TimeSpan.FromMilliseconds(250);

    private readonly IgdbOptions _options;
    private readonly IHttpClient _httpClient;
    private readonly IIgdbKeysProvider _keysProvider;
    private readonly IIgdbTokenProvider _tokenProvider;
    private readonly ILocalizationService _localizationService;
    private readonly Logger _logger;

    public IgdbProxy(IOptions<IgdbOptions> options,
                     IHttpClient httpClient,
                     IIgdbKeysProvider keysProvider,
                     IIgdbTokenProvider tokenProvider,
                     ILocalizationService localizationService,
                     Logger logger)
    {
        _options = options.Value;
        _httpClient = httpClient;
        _keysProvider = keysProvider;
        _tokenProvider = tokenProvider;
        _localizationService = localizationService;
        _logger = logger;
    }

    public List<IgdbGameResource> GetGames(string query)
    {
        var keys = _keysProvider.GetKeys();

        if (!keys.AreSet)
        {
            throw new IgdbException(_localizationService.GetLocalizedString("IgdbKeysMissing"));
        }

        var token = _tokenProvider.GetToken(keys);
        var response = Send(query, keys, token);

        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            _logger.Debug("IGDB refused the access token, renewing it");

            _tokenProvider.Discard(token);
            response = Send(query, keys, _tokenProvider.GetToken(keys));
        }

        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            throw new IgdbException("IGDB refused a new access token (HTTP 401).");
        }

        return response.Resource;
    }

    private HttpResponse<List<IgdbGameResource>> Send(string query, IgdbKeys keys, string token)
    {
        var request = new HttpRequest(_options.GamesUrl, HttpAccept.Json)
        {
            RateLimit = RateLimit,
            SuppressHttpErrorStatusCodes = [HttpStatusCode.Unauthorized],
            ContentSummary = query
        };

        request.Headers.ContentType = "text/plain";
        request.Headers.Set("Client-ID", keys.ClientId);
        request.Headers.Set("Authorization", $"Bearer {token}");
        request.SetContent(query);

        try
        {
            return _httpClient.Post<List<IgdbGameResource>>(request);
        }
        catch (Exception ex) when (ex is (HttpException and not TooManyRequestsException) or WebException or HttpRequestException)
        {
            throw new IgdbException("Unable to communicate with IGDB. {0}", ex, ex.Message);
        }
    }
}
