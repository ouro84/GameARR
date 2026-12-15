namespace NzbDrone.Core.MediaFiles
{
    public struct ScriptImportInfo
    {
        public string MediaFile { get; set; }
        public ScriptImportDecision Decision { get; set; }

        public ScriptImportInfo(string mediaFile, ScriptImportDecision decision)
        {
            MediaFile = mediaFile;
            Decision = decision;
        }
    }
}
