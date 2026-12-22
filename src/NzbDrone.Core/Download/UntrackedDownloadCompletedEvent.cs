using System.Collections.Generic;
using NzbDrone.Common.Messaging;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Download
{
    public class UntrackedDownloadCompletedEvent : IEvent
    {
        public Game Game { get; private set; }
        public List<Content> Contents { get; private set; }
        public List<EpisodeFile> EpisodeFiles { get; private set; }
        public ParsedContentInfo ParsedContentInfo { get; private set; }
        public string SourcePath { get; private set; }

        public UntrackedDownloadCompletedEvent(Game game, List<Content> contents, List<EpisodeFile> episodeFiles, ParsedContentInfo parsedContentInfo, string sourcePath)
        {
            Game = game;
            Contents = contents;
            EpisodeFiles = episodeFiles;
            ParsedContentInfo = parsedContentInfo;
            SourcePath = sourcePath;
        }
    }
}
