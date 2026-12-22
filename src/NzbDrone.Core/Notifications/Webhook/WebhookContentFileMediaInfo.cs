using System.Collections.Generic;
using System.Linq;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.MediaInfo;

namespace NzbDrone.Core.Notifications.Webhook
{
    public class WebhookContentFileMediaInfo
    {
        public WebhookContentFileMediaInfo()
        {
        }

        public WebhookContentFileMediaInfo(EpisodeFile contentFile)
        {
            AudioChannels = MediaInfoFormatter.FormatAudioChannels(contentFile.MediaInfo.PrimaryAudioStream);
            AudioCodec = MediaInfoFormatter.FormatAudioCodec(contentFile.MediaInfo.PrimaryAudioStream, contentFile.SceneName);
            AudioLanguages = contentFile.MediaInfo.AudioStreams?.Select(l => l.Language).Distinct().ToList();
            Height = contentFile.MediaInfo.Height;
            Width = contentFile.MediaInfo.Width;
            Subtitles = contentFile.MediaInfo.SubtitleStreams?.Select(l => l.Language).Distinct().ToList();
            VideoCodec = MediaInfoFormatter.FormatVideoCodec(contentFile.MediaInfo, contentFile.SceneName);
            VideoDynamicRange = MediaInfoFormatter.FormatVideoDynamicRange(contentFile.MediaInfo);
            VideoDynamicRangeType = MediaInfoFormatter.FormatVideoDynamicRangeType(contentFile.MediaInfo);
        }

        public decimal AudioChannels { get; set; }
        public string AudioCodec { get; set; }
        public List<string> AudioLanguages { get; set; }
        public int Height { get; set; }
        public int Width { get; set; }
        public List<string> Subtitles { get; set; }
        public string VideoCodec { get; set; }
        public string VideoDynamicRange { get; set; }
        public string VideoDynamicRangeType { get; set; }
    }
}
