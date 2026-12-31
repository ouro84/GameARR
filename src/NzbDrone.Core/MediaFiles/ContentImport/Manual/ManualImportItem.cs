using System.Collections.Generic;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.MediaFiles.ContentImport.Manual
{
    public class ManualImportItem
    {
        public string Path { get; set; }
        public string RelativePath { get; set; }
        public string FolderName { get; set; }
        public string Name { get; set; }
        public long Size { get; set; }
        public Game Game { get; set; }
        public int? PlatformId { get; set; }
        public List<Content> Contents { get; set; }
        public int? ContentFileId { get; set; }
        public List<Language> Languages { get; set; } = new();

        // Null when the release is not known. Only to show it: the import reads it again.
        public ReleaseCriteria Criteria { get; set; }
        public string ReleaseGroup { get; set; }
        public string DownloadId { get; set; }
        public List<CustomFormat> CustomFormats { get; set; } = new();
        public int CustomFormatScore { get; set; }
        public int IndexerFlags { get; set; }
        public IEnumerable<ImportRejection> Rejections { get; set; } = new List<ImportRejection>();
    }
}
