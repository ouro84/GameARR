using System;
using System.Collections.Generic;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;

namespace NzbDrone.Core.Notifications.Webhook
{
    public class WebhookContentFile
    {
        public WebhookContentFile()
        {
        }

        public WebhookContentFile(EpisodeFile contentFile)
        {
            Id = contentFile.Id;
            RelativePath = contentFile.RelativePath;
            Path = System.IO.Path.Combine(contentFile.Series.Value.Path, contentFile.RelativePath);
            Quality = contentFile.Quality.Quality.Name;
            QualityVersion = contentFile.Quality.Revision.Version;
            ReleaseGroup = contentFile.ReleaseGroup;
            SceneName = contentFile.SceneName;
            Size = contentFile.Size;
            DateAdded = contentFile.DateAdded;
            Languages = contentFile.Languages;

            if (contentFile.MediaInfo != null)
            {
                MediaInfo = new WebhookContentFileMediaInfo(contentFile);
            }
        }

        public int Id { get; set; }
        public string RelativePath { get; set; }
        public string Path { get; set; }
        public string Quality { get; set; }
        public int QualityVersion { get; set; }
        public string ReleaseGroup { get; set; }
        public string SceneName { get; set; }
        public long Size { get; set; }
        public DateTime DateAdded { get; set; }
        public List<Language> Languages { get; set; }
        public WebhookContentFileMediaInfo MediaInfo { get; set; }
        public string SourcePath { get; set; }
        public string RecycleBinPath { get; set; }
    }
}
