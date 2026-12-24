using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.Download;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;

namespace NzbDrone.Core.MediaFiles.ContentImport.Specifications
{
    public class UpgradeSpecification : IImportDecisionEngineSpecification
    {
        private readonly IConfigService _configService;
        private readonly ICustomFormatCalculationService _formatService;
        private readonly Logger _logger;

        public UpgradeSpecification(IConfigService configService,
                                    ICustomFormatCalculationService formatService,
                                    Logger logger)
        {
            _configService = configService;
            _formatService = formatService;
            _logger = logger;
        }

        public ImportSpecDecision IsSatisfiedBy(LocalContent localContent, DownloadClientItem downloadClientItem)
        {
            var downloadPropersAndRepacks = _configService.DownloadPropersAndRepacks;
            var qualityProfile = localContent.Game.QualityProfile.Value;
            var qualityComparer = new QualityModelComparer(qualityProfile);

            foreach (var content in localContent.Contents.Where(e => e.ContentFileId > 0))
            {
                var contentFile = content.ContentFile.Value;

                if (contentFile == null)
                {
                    _logger.Trace("Unable to get content file details from the DB. ContentId: {0} ContentFileId: {1}", content.Id, content.ContentFileId);
                    continue;
                }

                var qualityCompare = qualityComparer.Compare(localContent.Quality.Quality, contentFile.Quality.Quality);

                if (qualityCompare < 0)
                {
                    _logger.Debug("This file isn't a quality upgrade for all contents. Existing quality: {0}. New Quality {1}. Skipping {2}", contentFile.Quality.Quality, localContent.Quality.Quality, localContent.Path);
                    return ImportSpecDecision.Reject(ImportRejectionReason.NotQualityUpgrade, "Not an upgrade for existing content file(s). Existing quality: {0}. New Quality {1}.", contentFile.Quality.Quality, localContent.Quality.Quality);
                }

                // Same quality, propers/repacks are preferred and it is not a revision update. Reject revision downgrade.

                if (qualityCompare == 0 &&
                    downloadPropersAndRepacks != ProperDownloadTypes.DoNotPrefer &&
                    localContent.Quality.Revision.CompareTo(contentFile.Quality.Revision) < 0)
                {
                    _logger.Debug("This file isn't a quality revision upgrade for all contents. Skipping {0}", localContent.Path);
                    return ImportSpecDecision.Reject(ImportRejectionReason.NotRevisionUpgrade, "Not a quality revision upgrade for existing content file(s)");
                }

                var currentFormats = _formatService.ParseCustomFormat(contentFile);
                var currentFormatScore = qualityProfile.CalculateCustomFormatScore(currentFormats);
                var newFormats = localContent.CustomFormats;
                var newFormatScore = localContent.CustomFormatScore;
                var newFormatsBeforeRename = localContent.OriginalFileNameCustomFormats;
                var newFormatScoreBeforeRename = localContent.OriginalFileNameCustomFormatScore;

                if (qualityCompare == 0 && newFormatScore < currentFormatScore)
                {
                    _logger.Debug("New item's custom formats [{0}] ({1}) do not improve on [{2}] ({3}), skipping",
                        newFormats != null ? newFormats.ConcatToString() : "",
                        newFormatScore,
                        currentFormats != null ? currentFormats.ConcatToString() : "",
                        currentFormatScore);

                    if (newFormatScoreBeforeRename > currentFormatScore)
                    {
                        return ImportSpecDecision.Reject(ImportRejectionReason.NotCustomFormatUpgradeAfterRename,
                            "Not a Custom Format upgrade for existing content file(s). AfterRename: [{0}] ({1}) do not improve on Existing: [{2}] ({3}) even though BeforeRename: [{4}] ({5}) did.",
                            newFormats != null ? newFormats.ConcatToString() : "",
                            newFormatScore,
                            currentFormats != null ? currentFormats.ConcatToString() : "",
                            currentFormatScore,
                            newFormatsBeforeRename != null ? newFormatsBeforeRename.ConcatToString() : "",
                            newFormatScoreBeforeRename);
                    }

                    return ImportSpecDecision.Reject(ImportRejectionReason.NotCustomFormatUpgrade,
                        "Not a Custom Format upgrade for existing content file(s). New: [{0}] ({1}) do not improve on Existing: [{2}] ({3})",
                        newFormats != null ? newFormats.ConcatToString() : "",
                        newFormatScore,
                        currentFormats != null ? currentFormats.ConcatToString() : "",
                        currentFormatScore);
                }

                _logger.Debug("New item's custom formats [{0}] ({1}) improve on [{2}] ({3}), accepting",
                    newFormats != null ? newFormats.ConcatToString() : "",
                    newFormatScore,
                    currentFormats != null ? currentFormats.ConcatToString() : "",
                    currentFormatScore);
            }

            return ImportSpecDecision.Accept();
        }
    }
}
