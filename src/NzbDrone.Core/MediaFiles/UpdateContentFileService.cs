using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.EnvironmentInfo;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Instrumentation.Extensions;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Platforms;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.MediaFiles
{
    public interface IUpdateContentFileService
    {
        void ChangeFileDateForFile(ContentFile contentFile, List<Content> contents);
    }

    public class UpdateContentFileService : IUpdateContentFileService,
                                            IHandle<GameScannedEvent>
    {
        private readonly IDiskProvider _diskProvider;
        private readonly IConfigService _configService;
        private readonly IContentService _contentService;
        private readonly IPlatformPathService _platformPathService;
        private readonly Logger _logger;

        public UpdateContentFileService(IDiskProvider diskProvider,
                                        IConfigService configService,
                                        IContentService contentService,
                                        IPlatformPathService platformPathService,
                                        Logger logger)
        {
            _diskProvider = diskProvider;
            _configService = configService;
            _contentService = contentService;
            _platformPathService = platformPathService;
            _logger = logger;
        }

        public void ChangeFileDateForFile(ContentFile contentFile, List<Content> contents)
        {
            ChangeFileDate(contentFile, contents);
        }

        private bool ChangeFileDate(ContentFile contentFile, List<Content> contents)
        {
            var contentFilePath = _platformPathService.GetPath(contentFile);
            var releaseDate = contents.First().ReleaseDate;

            if (!releaseDate.HasValue)
            {
                return false;
            }

            DateTime? localDate = _configService.FileDate switch
            {
                FileDateType.LocalReleaseDate => releaseDate.Value.ToLocalTime(),

                // Intentionally pass UTC as local per user preference
                FileDateType.UtcReleaseDate => DateTime.SpecifyKind(releaseDate.Value, DateTimeKind.Local),

                _ => null,
            };

            if (!localDate.HasValue)
            {
                return false;
            }

            return contentFile.IsFolder
                ? ChangeFolderDateToLocalDate(contentFilePath, localDate.Value)
                : ChangeFileDateToLocalDate(contentFilePath, localDate.Value);
        }

        // Only the folder: its files may be hard links to those that a torrent client is seeding
        private bool ChangeFolderDateToLocalDate(string folderPath, DateTime localDate)
        {
            try
            {
                _diskProvider.FolderSetLastWriteTime(folderPath, LimitToEpoch(localDate).ToUniversalTime());

                return true;
            }
            catch (Exception ex)
            {
                _logger.Warn(ex, "Unable to set date of folder [" + folderPath + "]");
            }

            return false;
        }

        private DateTime LimitToEpoch(DateTime localDate)
        {
            if (OsInfo.IsNotWindows && localDate.ToUniversalTime() < DateTimeExtensions.EpochTime)
            {
                _logger.Debug("Setting date of file to 1970-01-01 as actual release date is before that time and will not be set properly");
                return DateTimeExtensions.EpochTime.ToLocalTime();
            }

            return localDate;
        }

        private bool ChangeFileDateToLocalDate(string filePath, DateTime localDate)
        {
            // FileGetLastWrite returns UTC; convert to local to compare
            var oldLastWrite = _diskProvider.FileGetLastWrite(filePath).ToLocalTime();

            localDate = LimitToEpoch(localDate);

            if (!DateTime.Equals(localDate.WithoutTicks(), oldLastWrite.WithoutTicks()))
            {
                try
                {
                    // Preserve prior mtime subseconds per https://github.com/Sonarr/Sonarr/issues/7228
                    var mtime = localDate.WithTicksFrom(oldLastWrite);

                    _diskProvider.FileSetLastWriteTime(filePath, mtime);
                    _logger.Debug("Date of file [{0}] changed from '{1}' to '{2}'", filePath, oldLastWrite, mtime);

                    return true;
                }
                catch (Exception ex)
                {
                    _logger.Warn(ex, "Unable to set date of file [" + filePath + "]");
                }
            }

            return false;
        }

        public void Handle(GameScannedEvent message)
        {
            if (_configService.FileDate == FileDateType.None)
            {
                return;
            }

            var contents = _contentService.ContentsWithFiles(message.Game.Id);

            var contentFiles = new List<ContentFile>();
            var updated = new List<ContentFile>();

            foreach (var group in contents.GroupBy(e => e.ContentFileId))
            {
                var contentsInFile = group.Select(e => e).ToList();
                var contentFile = contentsInFile.First().ContentFile.Value;

                contentFiles.Add(contentFile);

                if (_platformPathService.GetState(contentFile.PlatformId) == PlatformFolderState.Usable && ChangeFileDate(contentFile, contentsInFile))
                {
                    updated.Add(contentFile);
                }
            }

            if (updated.Any())
            {
                _logger.ProgressDebug("Changed file date for {0} files of {1} in {2}", updated.Count, contentFiles.Count, message.Game.Title);
            }
            else
            {
                _logger.ProgressDebug("No file dates changed for {0}", message.Game.Title);
            }
        }
    }
}
