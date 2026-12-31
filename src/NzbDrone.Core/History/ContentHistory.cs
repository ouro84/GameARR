using System;
using System.Collections.Generic;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.History
{
    public class ContentHistory : ModelBase
    {
        public const string DOWNLOAD_CLIENT = "downloadClient";
        public const string GAME_MATCH_TYPE = "gameMatchType";
        public const string RELEASE_SOURCE = "releaseSource";
        public const string RELEASE_GROUP = "releaseGroup";
        public const string SIZE = "size";
        public const string INDEXER = "indexer";

        public ContentHistory()
        {
            Data = new Dictionary<string, string>();
        }

        public int ContentId { get; set; }
        public int GameId { get; set; }
        public string SourceTitle { get; set; }
        public QualityModel Quality { get; set; }
        public DateTime Date { get; set; }
        public Content Content { get; set; }
        public Game Game { get; set; }
        public ContentHistoryEventType EventType { get; set; }
        public Dictionary<string, string> Data { get; set; }
        public List<Language> Languages { get; set; }
        public ReleaseCriteria Criteria { get; set; }
        public string DownloadId { get; set; }
    }

    public enum ContentHistoryEventType
    {
        Unknown = 0,
        Grabbed = 1,
        GameFolderImported = 2,
        DownloadFolderImported = 3,
        DownloadFailed = 4,
        ContentFileDeleted = 5,
        ContentFileRenamed = 6,
        DownloadIgnored = 7
    }
}
