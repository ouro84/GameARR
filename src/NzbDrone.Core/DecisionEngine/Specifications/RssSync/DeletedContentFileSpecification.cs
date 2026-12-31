using System.Linq;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Platforms;

namespace NzbDrone.Core.DecisionEngine.Specifications.RssSync
{
    public class DeletedContentFileSpecification : IDownloadDecisionEngineSpecification
    {
        private readonly IDiskProvider _diskProvider;
        private readonly IConfigService _configService;
        private readonly IPlatformPathService _platformPathService;
        private readonly Logger _logger;

        public DeletedContentFileSpecification(IDiskProvider diskProvider, IConfigService configService, IPlatformPathService platformPathService, Logger logger)
        {
            _diskProvider = diskProvider;
            _configService = configService;
            _platformPathService = platformPathService;
            _logger = logger;
        }

        public SpecificationPriority Priority => SpecificationPriority.Disk;
        public RejectionType Type => RejectionType.Temporary;

        public virtual DownloadSpecDecision IsSatisfiedBy(RemoteContent subject, ReleaseDecisionInformation information)
        {
            var platformIds = subject.Contents.Where(c => c.HasFile).Select(c => c.PlatformId).Distinct();
            var unusableReason = platformIds.Select(_platformPathService.FindUnusableReason).FirstOrDefault(reason => reason != null);

            // The file may still be there, on a disk that is not plugged in: it cannot be replaced either
            if (unusableReason != null && information.SearchCriteria is not { InteractiveSearch: true })
            {
                _logger.Debug("{0}. Skipping", unusableReason);
                return DownloadSpecDecision.Reject(DownloadRejectionReason.PlatformFolderUnusable, unusableReason);
            }

            if (!_configService.AutoUnmonitorPreviouslyDownloadedContents)
            {
                return DownloadSpecDecision.Accept();
            }

            if (information.SearchCriteria != null)
            {
                _logger.Debug("Skipping deleted content file check during search");
                return DownloadSpecDecision.Accept();
            }

            var missingContentFiles = subject.Contents
                                             .Where(v => v.ContentFileId != 0)
                                             .Select(v => v.ContentFile.Value)
                                             .DistinctBy(v => v.Id)
                                             .Where(IsContentFileMissing)
                                             .ToArray();

            if (missingContentFiles.Any())
            {
                foreach (var missingContentFile in missingContentFiles)
                {
                    _logger.Trace("Content file {0} is missing from disk.", missingContentFile.RelativePath);
                }

                _logger.Debug("Files for this content exist in the database but not on disk, will be unmonitored on next diskscan. skipping.");
                return DownloadSpecDecision.Reject(DownloadRejectionReason.ContentNotMonitored, "Content is not monitored");
            }

            return DownloadSpecDecision.Accept();
        }

        private bool IsContentFileMissing(ContentFile contentFile)
        {
            return _platformPathService.TryGetPath(contentFile, out var path) && !_diskProvider.ElementExists(path);
        }
    }
}
