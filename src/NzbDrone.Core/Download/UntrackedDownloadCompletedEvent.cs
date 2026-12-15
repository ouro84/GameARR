using System.Collections.Generic;
using NzbDrone.Common.Messaging;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Download
{
    public class UntrackedDownloadCompletedEvent : IEvent
    {
        public Game Series { get; private set; }
        public List<Content> Episodes { get; private set; }
        public List<EpisodeFile> EpisodeFiles { get; private set; }
        public ParsedEpisodeInfo ParsedEpisodeInfo { get; private set; }
        public string SourcePath { get; private set; }

        public UntrackedDownloadCompletedEvent(Game series, List<Content> episodes, List<EpisodeFile> episodeFiles, ParsedEpisodeInfo parsedEpisodeInfo, string sourcePath)
        {
            Series = series;
            Episodes = episodes;
            EpisodeFiles = episodeFiles;
            ParsedEpisodeInfo = parsedEpisodeInfo;
            SourcePath = sourcePath;
        }
    }
}
