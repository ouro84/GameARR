using System.Linq;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Platforms;
using NzbDrone.Core.Tv;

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
                                             .Where(v => IsContentFileMissing(subject.Game, v))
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

        private bool IsContentFileMissing(Game game, ContentFile contentFile)
        {
            var fullPath = _platformPathService.GetPath(game, contentFile);

            return !_diskProvider.ElementExists(fullPath);
        }
    }
}
