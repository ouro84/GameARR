using System;
using System.Collections.Generic;
using System.Linq;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.Download;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Parser.Model
{
    public class LocalContent
    {
        public string Path { get; set; }

        // The game is a whole folder (ADR 0007)
        public bool IsFolder { get; set; }
        public long Size { get; set; }
        public ParsedContentInfo FileContentInfo { get; set; }
        public ParsedContentInfo DownloadClientContentInfo { get; set; }
        public DownloadClientItem DownloadItem { get; set; }
        public ParsedContentInfo FolderContentInfo { get; set; }
        public Game Game { get; set; }
        public List<Content> Contents { get; set; } = [];
        public List<DeletedContentFile> OldFiles { get; set; }
        public QualityModel Quality { get; set; }
        public List<Language> Languages { get; set; } = [];

        // Null when the release of the file is not known, as after a disk scan
        public ReleaseCriteria Criteria { get; set; }
        public IndexerFlags IndexerFlags { get; set; }
        public MediaInfoModel MediaInfo { get; set; }
        public bool ExistingFile { get; set; }
        public bool SceneSource { get; set; }
        public string ReleaseGroup { get; set; }
        public string SceneName { get; set; }
        public List<CustomFormat> CustomFormats { get; set; } = [];
        public int CustomFormatScore { get; set; }
        public GrabbedReleaseInfo Release { get; set; }
        public bool ScriptImported { get; set; }
        public string FileNameBeforeRename { get; set; }

        public int PlatformId
        {
            get
            {
                var platformIds = Contents.Select(c => c.PlatformId).Distinct().ToList();

                if (platformIds.Empty())
                {
                    throw new InvalidPortException("Expected one port, but found none");
                }

                if (platformIds.Count > 1)
                {
                    throw new InvalidPortException("Expected one port, but found {0} ({1})", platformIds.Count, string.Join(", ", platformIds));
                }

                return platformIds.Single();
            }
        }

        public override string ToString()
        {
            return Path;
        }

        public string GetSceneOrFileName()
        {
            if (SceneName.IsNotNullOrWhiteSpace())
            {
                return SceneName;
            }

            if (Path.IsNotNullOrWhiteSpace())
            {
                return GetNameOnDisk();
            }

            return string.Empty;
        }

        public string GetNameOnDisk()
        {
            return IsFolder ? System.IO.Path.GetFileName(Path) : System.IO.Path.GetFileNameWithoutExtension(Path);
        }

        public ContentFile ToContentFile()
        {
            var contentFile = new ContentFile
            {
                DateAdded = DateTime.UtcNow,
                GameId = Game.Id,
                Path = Path.CleanFilePath(),
                IsFolder = IsFolder,
                Quality = Quality,
                MediaInfo = MediaInfo,
                Game = Game,
                PlatformId = PlatformId,
                Contents = Contents,
                ReleaseGroup = ReleaseGroup,
                Languages = Languages,
                Criteria = Criteria,
                IndexerFlags = IndexerFlags,
                SceneName = SceneName,
                OriginalFilePath = GetOriginalFilePath()
            };

            if (Game.Path.IsParentPath(contentFile.Path))
            {
                contentFile.RelativePath = Game.Path.GetRelativePath(Path.CleanFilePath());
            }

            return contentFile;
        }

        private string GetOriginalFilePath()
        {
            if (IsFolder)
            {
                return System.IO.Path.GetFileName(Path);
            }

            if (FolderContentInfo != null)
            {
                var folderPath = Path.GetAncestorPath(FolderContentInfo.ReleaseTitle);

                if (folderPath != null)
                {
                    return folderPath.GetParentPath().GetRelativePath(Path);
                }
            }

            var parentPath = Path.GetParentPath();
            var grandparentPath = parentPath.GetParentPath();

            if (grandparentPath != null)
            {
                return grandparentPath.GetRelativePath(Path);
            }

            return System.IO.Path.GetFileName(Path);
        }
    }
}
