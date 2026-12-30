using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Blocklisting;
using NzbDrone.Core.History;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.CustomFormats
{
    public interface ICustomFormatCalculationService
    {
        List<CustomFormat> ParseCustomFormat(RemoteContent remoteContent, long size);
        List<CustomFormat> ParseCustomFormat(ContentFile contentFile, Game series);
        List<CustomFormat> ParseCustomFormat(ContentFile contentFile);
        List<CustomFormat> ParseCustomFormat(Blocklist blocklist, Game series);
        List<CustomFormat> ParseCustomFormat(ContentHistory history, Game series);
        List<CustomFormat> ParseCustomFormat(LocalContent localContent, string fileName);
    }

    public class CustomFormatCalculationService : ICustomFormatCalculationService
    {
        private readonly ICustomFormatService _formatService;
        private readonly Logger _logger;

        public CustomFormatCalculationService(ICustomFormatService formatService, Logger logger)
        {
            _formatService = formatService;
            _logger = logger;
        }

        public List<CustomFormat> ParseCustomFormat(RemoteContent remoteContent, long size)
        {
            var input = new CustomFormatInput
            {
                ContentInfo = remoteContent.ParsedContentInfo,
                Series = remoteContent.Game,
                Size = size,
                Languages = remoteContent.Languages,
                IndexerFlags = remoteContent.Release?.IndexerFlags ?? 0,
                ReleaseType = remoteContent.ParsedContentInfo.ReleaseType
            };

            return ParseCustomFormat(input);
        }

        public List<CustomFormat> ParseCustomFormat(ContentFile contentFile, Game series)
        {
            return ParseCustomFormat(contentFile, series, _formatService.All());
        }

        public List<CustomFormat> ParseCustomFormat(ContentFile contentFile)
        {
            return ParseCustomFormat(contentFile, contentFile.Game.Value, _formatService.All());
        }

        public List<CustomFormat> ParseCustomFormat(Blocklist blocklist, Game series)
        {
            var parsed = GameReleaseParser.Parse(blocklist.SourceTitle);

            var contentInfo = new ParsedContentInfo
            {
                GameTitle = series.Title,
                ReleaseTitle = parsed?.ReleaseTitle ?? blocklist.SourceTitle,
                Quality = blocklist.Quality,
                Languages = blocklist.Languages,
                ReleaseGroup = parsed?.ReleaseGroup
            };

            var input = new CustomFormatInput
            {
                ContentInfo = contentInfo,
                Series = series,
                Size = blocklist.Size ?? 0,
                Languages = blocklist.Languages,
                IndexerFlags = blocklist.IndexerFlags,
                ReleaseType = blocklist.ReleaseType
            };

            return ParseCustomFormat(input);
        }

        public List<CustomFormat> ParseCustomFormat(ContentHistory history, Game series)
        {
            var parsed = GameReleaseParser.Parse(history.SourceTitle);

            long.TryParse(history.Data.GetValueOrDefault("size"), out var size);
            Enum.TryParse(history.Data.GetValueOrDefault("indexerFlags"), true, out IndexerFlags indexerFlags);
            Enum.TryParse(history.Data.GetValueOrDefault("releaseType"), out ReleaseType releaseType);

            var contentInfo = new ParsedContentInfo
            {
                GameTitle = series.Title,
                ReleaseTitle = parsed?.ReleaseTitle ?? history.SourceTitle,
                Quality = history.Quality,
                Languages = history.Languages,
                ReleaseGroup = parsed?.ReleaseGroup,
            };

            var input = new CustomFormatInput
            {
                ContentInfo = contentInfo,
                Series = series,
                Size = size,
                Languages = history.Languages,
                IndexerFlags = indexerFlags,
                ReleaseType = releaseType
            };

            return ParseCustomFormat(input);
        }

        public List<CustomFormat> ParseCustomFormat(LocalContent localContent, string fileName)
        {
            var contentInfo = new ParsedContentInfo
            {
                GameTitle = localContent.Game.Title,
                ReleaseTitle = localContent.SceneName.IsNotNullOrWhiteSpace() ? localContent.SceneName : Path.GetFileName(localContent.Path),
                Quality = localContent.Quality,
                Languages = localContent.Languages,
                ReleaseGroup = localContent.ReleaseGroup
            };

            var input = new CustomFormatInput
            {
                ContentInfo = contentInfo,
                Series = localContent.Game,
                Size = localContent.Size,
                Languages = localContent.Languages,
                IndexerFlags = localContent.IndexerFlags,
                ReleaseType = localContent.ReleaseType,
                Filename = fileName
            };

            return ParseCustomFormat(input);
        }

        private List<CustomFormat> ParseCustomFormat(CustomFormatInput input)
        {
            return ParseCustomFormat(input, _formatService.All());
        }

        private static List<CustomFormat> ParseCustomFormat(CustomFormatInput input, List<CustomFormat> allCustomFormats)
        {
            var matches = new List<CustomFormat>();

            foreach (var customFormat in allCustomFormats)
            {
                var specificationMatches = customFormat.Specifications
                    .GroupBy(t => t.GetType())
                    .Select(g => new SpecificationMatchesGroup
                    {
                        Matches = g.ToDictionary(t => t, t => t.IsSatisfiedBy(input))
                    })
                    .ToList();

                if (specificationMatches.All(x => x.DidMatch))
                {
                    matches.Add(customFormat);
                }
            }

            return matches.OrderBy(x => x.Name).ToList();
        }

        private List<CustomFormat> ParseCustomFormat(ContentFile contentFile, Game series, List<CustomFormat> allCustomFormats)
        {
            var releaseTitle = string.Empty;

            if (contentFile.SceneName.IsNotNullOrWhiteSpace())
            {
                _logger.Trace("Using scene name for release title: {0}", contentFile.SceneName);
                releaseTitle = contentFile.SceneName;
            }
            else if (contentFile.OriginalFilePath.IsNotNullOrWhiteSpace())
            {
                _logger.Trace("Using original file path for release title: {0}", Path.GetFileName(contentFile.OriginalFilePath));
                releaseTitle = Path.GetFileName(contentFile.OriginalFilePath);
            }
            else if (contentFile.RelativePath.IsNotNullOrWhiteSpace())
            {
                _logger.Trace("Using relative path for release title: {0}", Path.GetFileName(contentFile.RelativePath));
                releaseTitle = Path.GetFileName(contentFile.RelativePath);
            }

            var contentInfo = new ParsedContentInfo
            {
                GameTitle = series.Title,
                ReleaseTitle = releaseTitle,
                Quality = contentFile.Quality,
                Languages = contentFile.Languages,
                ReleaseGroup = contentFile.ReleaseGroup,
            };

            var input = new CustomFormatInput
            {
                ContentInfo = contentInfo,
                Series = series,
                Size = contentFile.Size,
                Languages = contentFile.Languages,
                IndexerFlags = contentFile.IndexerFlags,
                ReleaseType = contentFile.ReleaseType,
                Filename = Path.GetFileName(contentFile.RelativePath),
            };

            return ParseCustomFormat(input, allCustomFormats);
        }
    }
}
