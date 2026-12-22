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
        public long Size { get; set; }
        public ParsedContentInfo FileContentInfo { get; set; }
        public ParsedContentInfo DownloadClientContentInfo { get; set; }
        public DownloadClientItem DownloadItem { get; set; }
        public ParsedContentInfo FolderContentInfo { get; set; }
        public Game Game { get; set; }
        public List<Content> Contents { get; set; } = [];
        public List<DeletedEpisodeFile> OldFiles { get; set; }
        public QualityModel Quality { get; set; }
        public List<Language> Languages { get; set; } = [];
        public IndexerFlags IndexerFlags { get; set; }
        public ReleaseType ReleaseType { get; set; }
        public MediaInfoModel MediaInfo { get; set; }
        public bool ExistingFile { get; set; }
        public bool SceneSource { get; set; }
        public string ReleaseGroup { get; set; }
        public string ReleaseHash { get; set; }
        public string SceneName { get; set; }
        public bool OtherVideoFiles { get; set; }
        public List<CustomFormat> CustomFormats { get; set; } = [];
        public int CustomFormatScore { get; set; }
        public List<CustomFormat> OriginalFileNameCustomFormats { get; set; } = [];
        public int OriginalFileNameCustomFormatScore { get; set; }
        public GrabbedReleaseInfo Release { get; set; }
        public bool ScriptImported { get; set; }
        public string FileNameBeforeRename { get; set; }
        public string FileNameUsedForCustomFormatCalculation { get; set; }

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
                return System.IO.Path.GetFileNameWithoutExtension(Path);
            }

            return string.Empty;
        }

        public EpisodeFile ToEpisodeFile()
        {
            var episodeFile = new EpisodeFile
            {
                DateAdded = DateTime.UtcNow,
                SeriesId = Game.Id,
                Path = Path.CleanFilePath(),
                Quality = Quality,
                MediaInfo = MediaInfo,
                Series = Game,
                SeasonNumber = PlatformId,
                Episodes = Contents,
                ReleaseGroup = ReleaseGroup,
                ReleaseHash = ReleaseHash,
                Languages = Languages,
                IndexerFlags = IndexerFlags,
                ReleaseType = ReleaseType,
                SceneName = SceneName,
                OriginalFilePath = GetOriginalFilePath()
            };

            if (Game.Path.IsParentPath(episodeFile.Path))
            {
                episodeFile.RelativePath = Game.Path.GetRelativePath(Path.CleanFilePath());
            }

            if (episodeFile.ReleaseType == ReleaseType.Unknown)
            {
                episodeFile.ReleaseType = DownloadClientContentInfo?.ReleaseType ??
                                          FolderContentInfo?.ReleaseType ??
                                          FileContentInfo?.ReleaseType ??
                                          ReleaseType.Unknown;
            }

            return episodeFile;
        }

        private string GetOriginalFilePath()
        {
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
