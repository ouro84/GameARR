using System;
using System.Collections.Generic;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.Notifications.Webhook
{
    public class WebhookContentFile
    {
        public WebhookContentFile()
        {
        }

        public WebhookContentFile(ContentFile contentFile)
        {
            Id = contentFile.Id;
            RelativePath = contentFile.RelativePath;
            Path = System.IO.Path.Combine(contentFile.Game.Value.Path, contentFile.RelativePath);
            Criteria = contentFile.Criteria;
            ReleaseGroup = contentFile.ReleaseGroup;
            SceneName = contentFile.SceneName;
            Size = contentFile.Size;
            DateAdded = contentFile.DateAdded;
            Languages = contentFile.Languages;
        }

        public int Id { get; set; }
        public string RelativePath { get; set; }
        public string Path { get; set; }
        public ReleaseCriteria Criteria { get; set; }
        public string ReleaseGroup { get; set; }
        public string SceneName { get; set; }
        public long Size { get; set; }
        public DateTime DateAdded { get; set; }
        public List<Language> Languages { get; set; }
        public string SourcePath { get; set; }
        public string RecycleBinPath { get; set; }
    }
}
