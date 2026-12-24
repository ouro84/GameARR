namespace NzbDrone.Core.MediaFiles
{
    public class DeletedContentFile
    {
        public string RecycleBinPath { get; set; }
        public ContentFile ContentFile { get; set; }

        public DeletedContentFile(ContentFile contentFile, string recycleBinPath)
        {
            ContentFile = contentFile;
            RecycleBinPath = recycleBinPath;
        }
    }
}
