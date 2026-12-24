using System.Collections.Generic;

namespace NzbDrone.Core.MediaFiles
{
    public class RenameContentFilePreview
    {
        public int GameId { get; set; }
        public int PlatformId { get; set; }
        public List<int> ContentNumbers { get; set; }
        public int ContentFileId { get; set; }
        public string ExistingPath { get; set; }
        public string NewPath { get; set; }
    }
}
