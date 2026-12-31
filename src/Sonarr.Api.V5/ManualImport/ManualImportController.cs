using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles.ContentImport.Manual;
using Sonarr.Http;
using Sonarr.Http.REST;

namespace Sonarr.Api.V5.ManualImport;

[V5ApiController]
public class ManualImportController : Controller
{
    private readonly IManualImportService _manualImportService;

    public ManualImportController(IManualImportService manualImportService)
    {
        _manualImportService = manualImportService;
    }

    [HttpGet]
    [Produces("application/json")]
    public Ok<List<ManualImportResource>> GetMediaFiles(string? folder, int? gameId, int? platformId, [FromQuery] string[]? downloadIds = null, bool filterExistingFiles = true)
    {
        if (gameId.HasValue && downloadIds == null)
        {
            return TypedResults.Ok(_manualImportService.GetMediaFiles(gameId.Value, platformId).ToResource());
        }

        if (downloadIds != null && downloadIds.Any())
        {
            var files = new List<ManualImportItem>();

            foreach (var downloadId in downloadIds.Distinct())
            {
                files.AddRange(_manualImportService.GetMediaFiles(null, downloadId, gameId, filterExistingFiles));
            }

            return TypedResults.Ok(files.ToResource());
        }

        return TypedResults.Ok(_manualImportService.GetMediaFiles(folder, null, gameId, filterExistingFiles).ToResource());
    }

    [HttpPost]
    [Consumes("application/json")]
    public Results<Ok<List<ManualImportResource>>, BadRequest> ReprocessItems([FromBody] List<ManualImportReprocessResource> items)
    {
        if (items is { Count: 0 })
        {
            throw new BadRequestException("items must be provided");
        }

        var updatedItems = new List<ManualImportItem>();

        foreach (var item in items)
        {
            var processedItem = _manualImportService.ReprocessItem(item.Path, item.DownloadId, item.GameId, item.PlatformId, item.ContentIds ?? new List<int>(), item.ReleaseGroup, item.Languages, item.IndexerFlags);

            // Only use the processed item's languages and release group if the user hasn't specified them.
            // Languages won't be returned when reprocessing if the port/content isn't filled in yet and we don't want to return no languages to the client.
            if (processedItem.Languages.Empty() || item.Languages.Count > 1 || (item.Languages.SingleOrDefault() ?? Language.Unknown) == Language.Unknown)
            {
                processedItem.Languages = item.Languages;
            }

            if (item.ReleaseGroup != null)
            {
                processedItem.ReleaseGroup = item.ReleaseGroup;
            }

            if (item.PlatformId.HasValue && !processedItem.PlatformId.HasValue)
            {
                processedItem.PlatformId = item.PlatformId;
            }

            if (item.RelativePath.IsNotNullOrWhiteSpace())
            {
                processedItem.RelativePath = item.RelativePath;
            }

            updatedItems.Add(processedItem);
        }

        return TypedResults.Ok(updatedItems.ToResource());
    }
}
