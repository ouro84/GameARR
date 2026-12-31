using System;
using System.Collections.Generic;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.MediaFiles
{
    public class ContentFile : ModelBase
    {
        public int GameId { get; set; }
        public int PlatformId { get; set; }
        public string RelativePath { get; set; }
        public string Path { get; set; }

        // The game is a whole folder, whose files are not followed one by one (ADR 0007)
        public bool IsFolder { get; set; }
        public long Size { get; set; }
        public DateTime DateAdded { get; set; }
        public string OriginalFilePath { get; set; }
        public string SceneName { get; set; }
        public string ReleaseGroup { get; set; }
        public string ReleaseHash { get; set; }
        public QualityModel Quality { get; set; }
        public IndexerFlags IndexerFlags { get; set; }
        public MediaInfoModel MediaInfo { get; set; }
        public LazyLoaded<List<Content>> Contents { get; set; }
        public LazyLoaded<Game> Game { get; set; }
        public List<Language> Languages { get; set; }

        // Null when the release of the file is not known, as after a disk scan
        public ReleaseCriteria Criteria { get; set; }

        // What follows the last dot of a folder name is a part of the name
        public string GetExtension()
        {
            return IsFolder ? string.Empty : System.IO.Path.GetExtension(RelativePath ?? Path);
        }

        public override string ToString()
        {
            return string.Format("[{0}] {1}", Id, RelativePath);
        }
    }
}
