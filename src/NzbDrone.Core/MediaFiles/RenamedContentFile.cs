namespace NzbDrone.Core.MediaFiles
{
    public class RenamedContentFile
    {
        public ContentFile ContentFile { get; set; }
        public string PreviousPath { get; set; }
        public string PreviousRelativePath { get; set; }
    }
}
