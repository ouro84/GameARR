using System.Collections.Generic;

namespace NzbDrone.Core.MediaFiles
{
    public class ContentFileMoveResult
    {
        public ContentFileMoveResult()
        {
            OldFiles = new List<DeletedContentFile>();
        }

        public ContentFile ContentFile { get; set; }
        public List<DeletedContentFile> OldFiles { get; set; }
    }
}
