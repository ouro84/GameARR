using System;
using System.IO;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Download;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Platforms;

namespace NzbDrone.Core.MediaFiles.ContentImport.Specifications
{
    public class FreeSpaceSpecification : IImportDecisionEngineSpecification
    {
        private readonly IDiskProvider _diskProvider;
        private readonly IConfigService _configService;
        private readonly IPlatformPathService _platformPathService;
        private readonly Logger _logger;

        public FreeSpaceSpecification(IDiskProvider diskProvider, IConfigService configService, IPlatformPathService platformPathService, Logger logger)
        {
            _diskProvider = diskProvider;
            _configService = configService;
            _platformPathService = platformPathService;
            _logger = logger;
        }

        public ImportSpecDecision IsSatisfiedBy(LocalContent localContent, DownloadClientItem downloadClientItem)
        {
            if (_configService.SkipFreeSpaceCheckWhenImporting)
            {
                _logger.Debug("Skipping free space check when importing");
                return ImportSpecDecision.Accept();
            }

            try
            {
                if (localContent.ExistingFile)
                {
                    _logger.Debug("Skipping free space check for existing content");
                    return ImportSpecDecision.Accept();
                }

                // PlatformFolderSpecification gives the reason
                if (_platformPathService.GetState(localContent.PlatformId) != PlatformFolderState.Usable)
                {
                    _logger.Debug("Skipping free space check, the folder of the platform cannot be used");
                    return ImportSpecDecision.Accept();
                }

                var path = _platformPathService.GetFolder(localContent.PlatformId);
                var freeSpace = _diskProvider.GetAvailableSpace(path);

                if (!freeSpace.HasValue)
                {
                    _logger.Debug("Free space check returned an invalid result for: {0}", path);
                    return ImportSpecDecision.Accept();
                }

                if (freeSpace < localContent.Size + _configService.MinimumFreeSpaceWhenImporting.Megabytes())
                {
                    _logger.Warn("Not enough free space ({0}) to import: {1} ({2})", freeSpace, localContent, localContent.Size);
                    return ImportSpecDecision.Reject(ImportRejectionReason.MinimumFreeSpace, "Not enough free space");
                }
            }
            catch (DirectoryNotFoundException ex)
            {
                _logger.Error(ex, "Unable to check free disk space while importing.");
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Unable to check free disk space while importing. {0}", localContent.Path);
            }

            return ImportSpecDecision.Accept();
        }
    }
}
