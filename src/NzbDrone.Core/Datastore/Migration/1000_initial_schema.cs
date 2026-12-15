using FluentMigrator;
using NzbDrone.Core.Datastore.Migration.Framework;

namespace NzbDrone.Core.Datastore.Migration
{
    // Creates the whole schema of a new installation (ADR 0004). The version is above every
    // legacy Sonarr migration, so a legacy database fails on the first CREATE TABLE instead of
    // being taken as already migrated.
    [Migration(1000)]
    public class initial_schema : NzbDroneMigrationBase
    {
        protected override void MainDbUpgrade()
        {
            Create.TableForModel("AutoTagging")
                .WithColumn("Name").AsString().NotNullable().Unique()
                .WithColumn("Specifications").AsString().NotNullable().WithDefaultValue("[]")
                .WithColumn("RemoveTagsAutomatically").AsBoolean().NotNullable().WithDefaultValue(false)
                .WithColumn("Tags").AsString().NotNullable().WithDefaultValue("[]");

            Create.TableForModel("Blocklist")
                .WithColumn("SeriesId").AsInt32().NotNullable()
                .WithColumn("EpisodeIds").AsString().NotNullable()
                .WithColumn("SourceTitle").AsString().NotNullable()
                .WithColumn("Quality").AsString().NotNullable()
                .WithColumn("Date").AsDateTimeOffset().NotNullable()
                .WithColumn("PublishedDate").AsDateTimeOffset().Nullable()
                .WithColumn("Size").AsInt64().Nullable()
                .WithColumn("Protocol").AsInt32().Nullable()
                .WithColumn("Indexer").AsString().Nullable()
                .WithColumn("Message").AsString().Nullable()
                .WithColumn("TorrentInfoHash").AsString().Nullable()
                .WithColumn("Languages").AsString().NotNullable()
                .WithColumn("IndexerFlags").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("ReleaseType").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("Source").AsString().Nullable();

            Create.Index("IX_Blocklist_SeriesId").OnTable("Blocklist")
                .OnColumn("SeriesId").Ascending();

            Create.TableForModel("Commands")
                .WithColumn("Name").AsString().NotNullable()
                .WithColumn("Body").AsString().NotNullable()
                .WithColumn("Priority").AsInt32().NotNullable()
                .WithColumn("Status").AsInt32().NotNullable()
                .WithColumn("QueuedAt").AsDateTimeOffset().NotNullable()
                .WithColumn("StartedAt").AsDateTimeOffset().Nullable()
                .WithColumn("EndedAt").AsDateTimeOffset().Nullable()
                .WithColumn("Duration").AsString().Nullable()
                .WithColumn("Exception").AsString().Nullable()
                .WithColumn("Trigger").AsInt32().NotNullable()
                .WithColumn("Result").AsInt32().NotNullable();

            Create.TableForModel("Config")
                .WithColumn("Key").AsString().NotNullable().Unique()
                .WithColumn("Value").AsString().NotNullable();

            Create.TableForModel("CustomFilters")
                .WithColumn("Type").AsString().NotNullable()
                .WithColumn("Label").AsString().NotNullable()
                .WithColumn("Filters").AsString().NotNullable();

            Create.TableForModel("CustomFormats")
                .WithColumn("Name").AsString().NotNullable().Unique()
                .WithColumn("Specifications").AsString().NotNullable().WithDefaultValue("[]")
                .WithColumn("IncludeCustomFormatWhenRenaming").AsBoolean().NotNullable().WithDefaultValue(false);

            Create.TableForModel("DelayProfiles")
                .WithColumn("EnableUsenet").AsBoolean().NotNullable()
                .WithColumn("EnableTorrent").AsBoolean().NotNullable()
                .WithColumn("PreferredProtocol").AsInt32().NotNullable()
                .WithColumn("UsenetDelay").AsInt32().NotNullable()
                .WithColumn("TorrentDelay").AsInt32().NotNullable()
                .WithColumn("Order").AsInt32().NotNullable()
                .WithColumn("Tags").AsString().NotNullable()
                .WithColumn("BypassIfHighestQuality").AsBoolean().NotNullable().WithDefaultValue(false)
                .WithColumn("BypassIfAboveCustomFormatScore").AsBoolean().NotNullable().WithDefaultValue(false)
                .WithColumn("MinimumCustomFormatScore").AsInt32().Nullable();

            Create.TableForModel("DownloadClientStatus")
                .WithColumn("ProviderId").AsInt32().NotNullable().Unique()
                .WithColumn("InitialFailure").AsDateTimeOffset().Nullable()
                .WithColumn("MostRecentFailure").AsDateTimeOffset().Nullable()
                .WithColumn("EscalationLevel").AsInt32().NotNullable()
                .WithColumn("DisabledTill").AsDateTimeOffset().Nullable();

            Create.TableForModel("DownloadClients")
                .WithColumn("Enable").AsBoolean().NotNullable()
                .WithColumn("Name").AsString().NotNullable()
                .WithColumn("Implementation").AsString().NotNullable()
                .WithColumn("Settings").AsString().NotNullable()
                .WithColumn("ConfigContract").AsString().NotNullable()
                .WithColumn("Priority").AsInt32().NotNullable().WithDefaultValue(1)
                .WithColumn("RemoveCompletedDownloads").AsBoolean().NotNullable().WithDefaultValue(true)
                .WithColumn("RemoveFailedDownloads").AsBoolean().NotNullable().WithDefaultValue(true)
                .WithColumn("Tags").AsString().Nullable();

            Create.TableForModel("DownloadHistory")
                .WithColumn("EventType").AsInt32().NotNullable()
                .WithColumn("SeriesId").AsInt32().NotNullable()
                .WithColumn("DownloadId").AsString().NotNullable()
                .WithColumn("SourceTitle").AsString().NotNullable()
                .WithColumn("Date").AsDateTimeOffset().NotNullable()
                .WithColumn("Protocol").AsInt32().Nullable()
                .WithColumn("IndexerId").AsInt32().Nullable()
                .WithColumn("DownloadClientId").AsInt32().Nullable()
                .WithColumn("Release").AsString().Nullable()
                .WithColumn("Data").AsString().Nullable();

            Create.Index("IX_DownloadHistory_DownloadId").OnTable("DownloadHistory")
                .OnColumn("DownloadId").Ascending();

            Create.Index("IX_DownloadHistory_EventType").OnTable("DownloadHistory")
                .OnColumn("EventType").Ascending();

            Create.Index("IX_DownloadHistory_SeriesId").OnTable("DownloadHistory")
                .OnColumn("SeriesId").Ascending();

            Create.TableForModel("EpisodeFiles")
                .WithColumn("SeriesId").AsInt32().NotNullable()
                .WithColumn("Quality").AsString().NotNullable()
                .WithColumn("Size").AsInt64().NotNullable()
                .WithColumn("DateAdded").AsDateTimeOffset().NotNullable()
                .WithColumn("SeasonNumber").AsInt32().NotNullable()
                .WithColumn("SceneName").AsString().Nullable()
                .WithColumn("ReleaseGroup").AsString().Nullable()
                .WithColumn("MediaInfo").AsString().Nullable()
                .WithColumn("RelativePath").AsString().Nullable()
                .WithColumn("OriginalFilePath").AsString().Nullable()
                .WithColumn("Languages").AsString().NotNullable()
                .WithColumn("IndexerFlags").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("ReleaseType").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("ReleaseHash").AsString().Nullable();

            Create.Index("IX_EpisodeFiles_SeriesId").OnTable("EpisodeFiles")
                .OnColumn("SeriesId").Ascending();

            Create.TableForModel("Episodes")
                .WithColumn("SeriesId").AsInt32().NotNullable()
                .WithColumn("SeasonNumber").AsInt32().NotNullable()
                .WithColumn("EpisodeNumber").AsInt32().NotNullable()
                .WithColumn("Title").AsString().Nullable()
                .WithColumn("Overview").AsString().Nullable()
                .WithColumn("EpisodeFileId").AsInt32().Nullable()
                .WithColumn("AbsoluteEpisodeNumber").AsInt32().Nullable()
                .WithColumn("Monitored").AsBoolean().Nullable()
                .WithColumn("AirDateUtc").AsDateTimeOffset().Nullable()
                .WithColumn("AirDate").AsString().Nullable()
                .WithColumn("Ratings").AsString().Nullable()
                .WithColumn("Images").AsString().Nullable()
                .WithColumn("LastSearchTime").AsDateTimeOffset().Nullable()
                .WithColumn("AiredAfterSeasonNumber").AsInt32().Nullable()
                .WithColumn("AiredBeforeSeasonNumber").AsInt32().Nullable()
                .WithColumn("AiredBeforeEpisodeNumber").AsInt32().Nullable()
                .WithColumn("TvdbId").AsInt32().Nullable()
                .WithColumn("Runtime").AsInt32().NotNullable()
                .WithColumn("FinaleType").AsString().Nullable();

            Create.Index("IX_Episodes_EpisodeFileId").OnTable("Episodes")
                .OnColumn("EpisodeFileId").Ascending();

            Create.Index("IX_Episodes_SeriesId").OnTable("Episodes")
                .OnColumn("SeriesId").Ascending();

            Create.Index("IX_Episodes_SeriesId_AirDate").OnTable("Episodes")
                .OnColumn("SeriesId").Ascending()
                .OnColumn("AirDate").Ascending();

            Create.Index("IX_Episodes_SeriesId_SeasonNumber_EpisodeNumber").OnTable("Episodes")
                .OnColumn("SeriesId").Ascending()
                .OnColumn("SeasonNumber").Ascending()
                .OnColumn("EpisodeNumber").Ascending();

            Create.TableForModel("History")
                .WithColumn("EpisodeId").AsInt32().NotNullable()
                .WithColumn("SeriesId").AsInt32().NotNullable()
                .WithColumn("SourceTitle").AsString().NotNullable()
                .WithColumn("Date").AsDateTimeOffset().NotNullable()
                .WithColumn("Quality").AsString().NotNullable()
                .WithColumn("Data").AsString().NotNullable()
                .WithColumn("EventType").AsInt32().Nullable()
                .WithColumn("DownloadId").AsString().Nullable()
                .WithColumn("Languages").AsString().NotNullable();

            Create.Index("IX_History_Date").OnTable("History")
                .OnColumn("Date").Ascending();

            Create.Index("IX_History_DownloadId_Date").OnTable("History")
                .OnColumn("DownloadId").Ascending()
                .OnColumn("Date").Descending();

            Create.Index("IX_History_EpisodeId_Date").OnTable("History")
                .OnColumn("EpisodeId").Ascending()
                .OnColumn("Date").Descending();

            Create.Index("IX_History_EventType").OnTable("History")
                .OnColumn("EventType").Ascending();

            Create.Index("IX_History_SeriesId").OnTable("History")
                .OnColumn("SeriesId").Ascending();

            Create.TableForModel("ImportListExclusions")
                .WithColumn("TvdbId").AsInt32().NotNullable()
                .WithColumn("Title").AsString().NotNullable();

            Create.Index("IX_ImportListExclusions_TvdbId").OnTable("ImportListExclusions")
                .OnColumn("TvdbId").Ascending()
                .WithOptions().Unique();

            Create.TableForModel("ImportListItems")
                .WithColumn("ImportListId").AsInt32().NotNullable()
                .WithColumn("Title").AsString().NotNullable()
                .WithColumn("TvdbId").AsInt32().NotNullable()
                .WithColumn("Year").AsInt32().Nullable()
                .WithColumn("TmdbId").AsInt32().Nullable()
                .WithColumn("ImdbId").AsString().Nullable()
                .WithColumn("MalId").AsInt32().Nullable()
                .WithColumn("AniListId").AsInt32().Nullable()
                .WithColumn("ReleaseDate").AsDateTimeOffset().Nullable();

            Create.TableForModel("ImportListStatus")
                .WithColumn("ProviderId").AsInt32().NotNullable().Unique()
                .WithColumn("InitialFailure").AsDateTimeOffset().Nullable()
                .WithColumn("MostRecentFailure").AsDateTimeOffset().Nullable()
                .WithColumn("EscalationLevel").AsInt32().NotNullable()
                .WithColumn("DisabledTill").AsDateTimeOffset().Nullable()
                .WithColumn("LastInfoSync").AsDateTimeOffset().Nullable()
                .WithColumn("HasRemovedItemSinceLastClean").AsBoolean().NotNullable().WithDefaultValue(false);

            Create.TableForModel("ImportLists")
                .WithColumn("Name").AsString().NotNullable().Unique()
                .WithColumn("Implementation").AsString().NotNullable()
                .WithColumn("Settings").AsString().Nullable()
                .WithColumn("ConfigContract").AsString().Nullable()
                .WithColumn("EnableAutomaticAdd").AsBoolean().Nullable()
                .WithColumn("RootFolderPath").AsString().NotNullable()
                .WithColumn("ShouldMonitor").AsInt32().NotNullable()
                .WithColumn("QualityProfileId").AsInt32().NotNullable()
                .WithColumn("Tags").AsString().Nullable()
                .WithColumn("SeriesType").AsInt32().NotNullable()
                .WithColumn("SeasonFolder").AsBoolean().NotNullable()
                .WithColumn("SearchForMissingEpisodes").AsBoolean().NotNullable()
                .WithColumn("MonitorNewItems").AsInt32().NotNullable()
                .WithColumn("Language").AsInt32().Nullable()
                .WithColumn("TagExisting").AsInt32().NotNullable().WithDefaultValue(0);

            Create.TableForModel("IndexerStatus")
                .WithColumn("ProviderId").AsInt32().NotNullable().Unique()
                .WithColumn("InitialFailure").AsDateTimeOffset().Nullable()
                .WithColumn("MostRecentFailure").AsDateTimeOffset().Nullable()
                .WithColumn("EscalationLevel").AsInt32().NotNullable()
                .WithColumn("DisabledTill").AsDateTimeOffset().Nullable()
                .WithColumn("LastRssSyncReleaseInfo").AsString().Nullable();

            Create.TableForModel("Indexers")
                .WithColumn("Name").AsString().NotNullable().Unique()
                .WithColumn("Implementation").AsString().NotNullable()
                .WithColumn("Settings").AsString().Nullable()
                .WithColumn("ConfigContract").AsString().Nullable()
                .WithColumn("EnableRss").AsBoolean().Nullable()
                .WithColumn("EnableAutomaticSearch").AsBoolean().Nullable()
                .WithColumn("EnableInteractiveSearch").AsBoolean().NotNullable()
                .WithColumn("Priority").AsInt32().NotNullable().WithDefaultValue(25)
                .WithColumn("Tags").AsString().Nullable()
                .WithColumn("DownloadClientId").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("SeasonSearchMaximumSingleEpisodeAge").AsInt32().NotNullable().WithDefaultValue(0);

            Create.TableForModel("NamingConfig")
                .WithColumn("MultiEpisodeStyle").AsInt32().NotNullable()
                .WithColumn("RenameEpisodes").AsBoolean().Nullable()
                .WithColumn("StandardEpisodeFormat").AsString().Nullable()
                .WithColumn("DailyEpisodeFormat").AsString().Nullable()
                .WithColumn("SeasonFolderFormat").AsString().Nullable()
                .WithColumn("SeriesFolderFormat").AsString().Nullable()
                .WithColumn("AnimeEpisodeFormat").AsString().Nullable()
                .WithColumn("ReplaceIllegalCharacters").AsBoolean().NotNullable().WithDefaultValue(true)
                .WithColumn("SpecialsFolderFormat").AsString().Nullable()
                .WithColumn("ColonReplacementFormat").AsInt32().NotNullable().WithDefaultValue(4)
                .WithColumn("CustomColonReplacementFormat").AsString().NotNullable().WithDefaultValue("");

            Create.TableForModel("NotificationStatus")
                .WithColumn("ProviderId").AsInt32().NotNullable().Unique()
                .WithColumn("InitialFailure").AsDateTimeOffset().Nullable()
                .WithColumn("MostRecentFailure").AsDateTimeOffset().Nullable()
                .WithColumn("EscalationLevel").AsInt32().NotNullable()
                .WithColumn("DisabledTill").AsDateTimeOffset().Nullable();

            Create.TableForModel("Notifications")
                .WithColumn("Name").AsString().NotNullable()
                .WithColumn("OnGrab").AsBoolean().NotNullable()
                .WithColumn("OnDownload").AsBoolean().NotNullable()
                .WithColumn("Settings").AsString().NotNullable()
                .WithColumn("Implementation").AsString().NotNullable()
                .WithColumn("ConfigContract").AsString().Nullable()
                .WithColumn("OnUpgrade").AsBoolean().Nullable()
                .WithColumn("Tags").AsString().Nullable()
                .WithColumn("OnRename").AsBoolean().NotNullable()
                .WithColumn("OnHealthIssue").AsBoolean().NotNullable().WithDefaultValue(false)
                .WithColumn("IncludeHealthWarnings").AsBoolean().NotNullable().WithDefaultValue(false)
                .WithColumn("OnSeriesDelete").AsBoolean().NotNullable().WithDefaultValue(false)
                .WithColumn("OnEpisodeFileDelete").AsBoolean().NotNullable().WithDefaultValue(false)
                .WithColumn("OnEpisodeFileDeleteForUpgrade").AsBoolean().NotNullable().WithDefaultValue(true)
                .WithColumn("OnApplicationUpdate").AsBoolean().NotNullable().WithDefaultValue(false)
                .WithColumn("OnManualInteractionRequired").AsBoolean().NotNullable().WithDefaultValue(false)
                .WithColumn("OnSeriesAdd").AsBoolean().NotNullable().WithDefaultValue(false)
                .WithColumn("OnHealthRestored").AsBoolean().NotNullable().WithDefaultValue(false)
                .WithColumn("OnImportComplete").AsBoolean().NotNullable().WithDefaultValue(false);

            Create.TableForModel("OidcLogouts")
                .WithColumn("SessionId").AsString().Nullable()
                .WithColumn("Subject").AsString().Nullable()
                .WithColumn("Timestamp").AsDateTimeOffset().NotNullable();

            Create.TableForModel("PendingReleases")
                .WithColumn("SeriesId").AsInt32().NotNullable()
                .WithColumn("Title").AsString().NotNullable()
                .WithColumn("Added").AsDateTimeOffset().NotNullable()
                .WithColumn("ParsedEpisodeInfo").AsString().NotNullable()
                .WithColumn("Release").AsString().NotNullable()
                .WithColumn("Reason").AsInt32().NotNullable()
                .WithColumn("AdditionalInfo").AsString().Nullable();

            Create.TableForModel("QualityDefinitions")
                .WithColumn("Quality").AsInt32().NotNullable().Unique()
                .WithColumn("Title").AsString().NotNullable().Unique();

            Create.TableForModel("QualityProfileQualityRanks")
                .WithColumn("ProfileId").AsInt32().NotNullable()
                .WithColumn("QualityId").AsInt32().NotNullable()
                .WithColumn("Score").AsDouble().NotNullable();

            Create.Index("IX_QualityProfileQualityRanks_ProfileId_QualityId").OnTable("QualityProfileQualityRanks")
                .OnColumn("ProfileId").Ascending()
                .OnColumn("QualityId").Ascending()
                .WithOptions().Unique();

            Create.TableForModel("QualityProfiles")
                .WithColumn("Name").AsString().NotNullable().Unique()
                .WithColumn("Cutoff").AsInt32().NotNullable()
                .WithColumn("Items").AsString().NotNullable()
                .WithColumn("UpgradeAllowed").AsBoolean().Nullable()
                .WithColumn("FormatItems").AsString().NotNullable().WithDefaultValue("[]")
                .WithColumn("MinFormatScore").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("CutoffFormatScore").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("MinUpgradeFormatScore").AsInt32().NotNullable().WithDefaultValue(1);

            Create.TableForModel("ReleaseProfiles")
                .WithColumn("Required").AsString().Nullable()
                .WithColumn("Ignored").AsString().Nullable()
                .WithColumn("Tags").AsString().NotNullable()
                .WithColumn("Enabled").AsBoolean().NotNullable()
                .WithColumn("Name").AsString().Nullable()
                .WithColumn("ExcludedTags").AsString().NotNullable()
                .WithColumn("IndexerIds").AsString().NotNullable()
                .WithColumn("AirDateRestriction").AsBoolean().NotNullable().WithDefaultValue(false)
                .WithColumn("AirDateGracePeriod").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("AllowSeasonPackWithoutAllEpisodesAired").AsBoolean().NotNullable().WithDefaultValue(false);

            Create.TableForModel("RemotePathMappings")
                .WithColumn("Host").AsString().NotNullable()
                .WithColumn("RemotePath").AsString().NotNullable()
                .WithColumn("LocalPath").AsString().NotNullable();

            Create.TableForModel("RootFolders")
                .WithColumn("Path").AsString().NotNullable().Unique();

            Create.TableForModel("ScheduledTasks")
                .WithColumn("TypeName").AsString().NotNullable().Unique()
                .WithColumn("Interval").AsInt32().NotNullable()
                .WithColumn("LastExecution").AsDateTimeOffset().NotNullable()
                .WithColumn("LastStartTime").AsDateTimeOffset().Nullable();

            Create.TableForModel("Series")
                .WithColumn("TvdbId").AsInt32().NotNullable().Unique()
                .WithColumn("TvRageId").AsInt32().NotNullable()
                .WithColumn("ImdbId").AsString().Nullable()
                .WithColumn("Title").AsString().NotNullable()
                .WithColumn("TitleSlug").AsString().Nullable()
                .WithColumn("CleanTitle").AsString().NotNullable()
                .WithColumn("Status").AsInt32().NotNullable()
                .WithColumn("Overview").AsString().Nullable()
                .WithColumn("AirTime").AsString().Nullable()
                .WithColumn("Images").AsString().NotNullable()
                .WithColumn("Path").AsString().NotNullable()
                .WithColumn("Monitored").AsBoolean().NotNullable()
                .WithColumn("SeasonFolder").AsBoolean().NotNullable()
                .WithColumn("LastInfoSync").AsDateTimeOffset().Nullable()
                .WithColumn("Runtime").AsInt32().NotNullable()
                .WithColumn("SeriesType").AsInt32().NotNullable()
                .WithColumn("Network").AsString().Nullable()
                .WithColumn("FirstAired").AsDateTimeOffset().Nullable()
                .WithColumn("Year").AsInt32().Nullable()
                .WithColumn("Seasons").AsString().Nullable()
                .WithColumn("Actors").AsString().Nullable()
                .WithColumn("Ratings").AsString().Nullable()
                .WithColumn("Genres").AsString().Nullable()
                .WithColumn("Certification").AsString().Nullable()
                .WithColumn("SortTitle").AsString().Nullable()
                .WithColumn("QualityProfileId").AsInt32().Nullable()
                .WithColumn("Tags").AsString().Nullable()
                .WithColumn("Added").AsDateTimeOffset().Nullable()
                .WithColumn("AddOptions").AsString().Nullable()
                .WithColumn("TvMazeId").AsInt32().NotNullable()
                .WithColumn("OriginalLanguage").AsInt32().NotNullable()
                .WithColumn("LastAired").AsDateTimeOffset().Nullable()
                .WithColumn("MonitorNewItems").AsInt32().NotNullable()
                .WithColumn("TmdbId").AsInt32().NotNullable()
                .WithColumn("Language").AsInt32().Nullable()
                .WithColumn("OriginalTitle").AsString().Nullable()
                .WithColumn("CleanOriginalTitle").AsString().Nullable()
                .WithColumn("SeasonType").AsString().Nullable()
                .WithColumn("SeasonTypes").AsString().Nullable()
                .WithColumn("MalIds").AsString().NotNullable()
                .WithColumn("AniListIds").AsString().NotNullable()
                .WithColumn("OriginalCountry").AsString().Nullable()
                .WithColumn("PendingPath").AsString().Nullable();

            Create.Index("IX_Series_CleanOriginalTitle").OnTable("Series")
                .OnColumn("CleanOriginalTitle").Ascending();

            Create.Index("IX_Series_CleanTitle").OnTable("Series")
                .OnColumn("CleanTitle").Ascending();

            Create.Index("IX_Series_Path").OnTable("Series")
                .OnColumn("Path").Ascending();

            Create.Index("IX_Series_TitleSlug").OnTable("Series")
                .OnColumn("TitleSlug").Ascending();

            Create.Index("IX_Series_TmdbId").OnTable("Series")
                .OnColumn("TmdbId").Ascending();

            Create.Index("IX_Series_TvMazeId").OnTable("Series")
                .OnColumn("TvMazeId").Ascending();

            Create.Index("IX_Series_TvRageId").OnTable("Series")
                .OnColumn("TvRageId").Ascending();

            Create.TableForModel("SeriesTranslations")
                .WithColumn("SeriesId").AsInt32().NotNullable()
                .WithColumn("Title").AsString().Nullable()
                .WithColumn("CleanTitle").AsString().Nullable()
                .WithColumn("Overview").AsString().Nullable()
                .WithColumn("Language").AsInt32().NotNullable();

            Create.Index("IX_SeriesTranslations_SeriesId").OnTable("SeriesTranslations")
                .OnColumn("SeriesId").Ascending();

            Create.TableForModel("Tags")
                .WithColumn("Label").AsString().NotNullable().Unique();

            Create.TableForModel("Users")
                .WithColumn("Identifier").AsString().NotNullable().Unique()
                .WithColumn("Username").AsString().NotNullable().Unique()
                .WithColumn("Password").AsString().NotNullable()
                .WithColumn("Salt").AsString().Nullable()
                .WithColumn("Iterations").AsInt32().Nullable();

            IfDatabase(ProcessorIdConstants.SQLite).Execute.Sql(
                "CREATE INDEX \"IX_History_QualityId\" ON \"History\" (json_extract(\"Quality\", '$.quality'));");
            IfDatabase(ProcessorIdConstants.PostgreSQL).Execute.Sql(
                "CREATE INDEX \"IX_History_QualityId\" ON \"History\" (((\"Quality\"::jsonb ->> 'quality')::int));");

            IfDatabase(ProcessorIdConstants.SQLite).Execute.Sql(
                "CREATE INDEX \"IX_EpisodeFiles_QualityId\" ON \"EpisodeFiles\" (json_extract(\"Quality\", '$.quality'));");
            IfDatabase(ProcessorIdConstants.PostgreSQL).Execute.Sql(
                "CREATE INDEX \"IX_EpisodeFiles_QualityId\" ON \"EpisodeFiles\" (((\"Quality\"::jsonb ->> 'quality')::int));");

            IfDatabase(ProcessorIdConstants.SQLite).Execute.Sql(
                "CREATE INDEX \"IX_Blocklist_QualityId\" ON \"Blocklist\" (json_extract(\"Quality\", '$.quality'));");
            IfDatabase(ProcessorIdConstants.PostgreSQL).Execute.Sql(
                "CREATE INDEX \"IX_Blocklist_QualityId\" ON \"Blocklist\" (((\"Quality\"::jsonb ->> 'quality')::int));");

            Insert.IntoTable("Config").Row(new
            {
                Key = "enablecompleteddownloadhandling",
                Value = "True"
            });

            Insert.IntoTable("DelayProfiles").Row(new
            {
                EnableUsenet = true,
                EnableTorrent = true,
                PreferredProtocol = 1,
                UsenetDelay = 0,
                TorrentDelay = 0,
                Order = int.MaxValue,
                Tags = "[]",
                BypassIfHighestQuality = true
            });
        }

        protected override void LogDbUpgrade()
        {
            Create.TableForModel("Logs")
                .WithColumn("Message").AsString().NotNullable()
                .WithColumn("Time").AsDateTimeOffset().NotNullable()
                .WithColumn("Logger").AsString().NotNullable()
                .WithColumn("Exception").AsString().Nullable()
                .WithColumn("ExceptionType").AsString().Nullable()
                .WithColumn("Level").AsString().NotNullable();

            Create.Index("IX_Logs_Time").OnTable("Logs")
                .OnColumn("Time").Ascending();

            Create.TableForModel("UpdateHistory")
                .WithColumn("Date").AsDateTimeOffset().NotNullable()
                .WithColumn("Version").AsString().NotNullable()
                .WithColumn("EventType").AsInt32().NotNullable();

            Create.Index("IX_UpdateHistory_Date").OnTable("UpdateHistory")
                .OnColumn("Date").Ascending();
        }
    }
}
