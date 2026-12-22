using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.IO;
using System.Linq;
using FluentValidation.Results;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Processes;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.HealthCheck;
using NzbDrone.Core.Localization;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Tags;
using NzbDrone.Core.ThingiProvider;
using NzbDrone.Core.Tv;
using NzbDrone.Core.Validation;

namespace NzbDrone.Core.Notifications.CustomScript
{
    public class CustomScript : NotificationBase<CustomScriptSettings>
    {
        private readonly IConfigFileProvider _configFileProvider;
        private readonly IConfigService _configService;
        private readonly IDiskProvider _diskProvider;
        private readonly IProcessProvider _processProvider;
        private readonly ITagRepository _tagRepository;
        private readonly ILocalizationService _localizationService;
        private readonly Logger _logger;

        public CustomScript(IConfigFileProvider configFileProvider,
            IConfigService configService,
            IDiskProvider diskProvider,
            IProcessProvider processProvider,
            ITagRepository tagRepository,
            ILocalizationService localizationService,
            Logger logger)
        {
            _configFileProvider = configFileProvider;
            _configService = configService;
            _diskProvider = diskProvider;
            _processProvider = processProvider;
            _tagRepository = tagRepository;
            _localizationService = localizationService;
            _logger = logger;
        }

        public override string Name => _localizationService.GetLocalizedString("NotificationsCustomScriptSettingsName");

        public override string Link => "https://wiki.servarr.com/sonarr/settings#connections";

        public override ProviderMessage Message => new ProviderMessage(_localizationService.GetLocalizedString("NotificationsCustomScriptSettingsProviderMessage", new Dictionary<string, object> { { "eventTypeTest", "Test" } }), ProviderMessageType.Warning);

        public override void OnGrab(GrabMessage message)
        {
            var game = message.Game;
            var remoteContent = message.RemoteContent;
            var releaseGroup = remoteContent.ParsedContentInfo.ReleaseGroup;
            var environmentVariables = new StringDictionary();

            AddInstanceVariables(environmentVariables, "Grab");
            AddGameVariables(environmentVariables, game);

            environmentVariables.Add("Sonarr_Release_ContentCount", remoteContent.Contents.Count.ToString());
            environmentVariables.Add("Sonarr_Release_PlatformId", remoteContent.Contents.First().PlatformId.ToString());
            environmentVariables.Add("Sonarr_Release_ContentNumbers", string.Join(",", remoteContent.Contents.Select(e => e.ContentNumber)));
            environmentVariables.Add("Sonarr_Release_ContentReleaseDates", string.Join(",", remoteContent.Contents.Select(e => e.ReleaseDate)));
            environmentVariables.Add("Sonarr_Release_ContentTitles", string.Join("|", remoteContent.Contents.Select(e => e.Title)));
            environmentVariables.Add("Sonarr_Release_ContentOverviews", string.Join("|", remoteContent.Contents.Select(e => e.Overview)));
            environmentVariables.Add("Sonarr_Release_Title", remoteContent.Release.Title);
            environmentVariables.Add("Sonarr_Release_Indexer", remoteContent.Release.Indexer ?? string.Empty);
            environmentVariables.Add("Sonarr_Release_Size", remoteContent.Release.Size.ToString());
            environmentVariables.Add("Sonarr_Release_Quality", remoteContent.ParsedContentInfo.Quality.Quality.Name);
            environmentVariables.Add("Sonarr_Release_QualityVersion", remoteContent.ParsedContentInfo.Quality.Revision.Version.ToString());
            environmentVariables.Add("Sonarr_Release_ReleaseGroup", releaseGroup ?? string.Empty);
            environmentVariables.Add("Sonarr_Release_IndexerFlags", remoteContent.Release.IndexerFlags.ToString());
            environmentVariables.Add("Sonarr_Download_Client", message.DownloadClientName ?? string.Empty);
            environmentVariables.Add("Sonarr_Download_Client_Type", message.DownloadClientType ?? string.Empty);
            environmentVariables.Add("Sonarr_Download_Id", message.DownloadId ?? string.Empty);
            environmentVariables.Add("Sonarr_Release_CustomFormat", string.Join("|", remoteContent.CustomFormats));
            environmentVariables.Add("Sonarr_Release_CustomFormatScore", remoteContent.CustomFormatScore.ToString());
            environmentVariables.Add("Sonarr_Release_ReleaseType", remoteContent.ParsedContentInfo.ReleaseType.ToString());

            ExecuteScript(environmentVariables);
        }

        public override void OnDownload(DownloadMessage message)
        {
            var game = message.Game;
            var contentFile = message.ContentFile;
            var sourcePath = message.SourcePath;
            var environmentVariables = new StringDictionary();

            AddInstanceVariables(environmentVariables, "Download");
            AddGameVariables(environmentVariables, game);

            environmentVariables.Add("Sonarr_IsUpgrade", message.OldFiles.Any().ToString());
            environmentVariables.Add("Sonarr_ContentFile_Id", contentFile.Id.ToString());
            environmentVariables.Add("Sonarr_ContentFile_ContentCount", contentFile.Episodes.Value.Count.ToString());
            environmentVariables.Add("Sonarr_ContentFile_RelativePath", contentFile.RelativePath);
            environmentVariables.Add("Sonarr_ContentFile_Path", Path.Combine(game.Path, contentFile.RelativePath));
            environmentVariables.Add("Sonarr_ContentFile_ContentIds", string.Join(",", contentFile.Episodes.Value.Select(e => e.Id)));
            environmentVariables.Add("Sonarr_ContentFile_PlatformId", contentFile.SeasonNumber.ToString());
            environmentVariables.Add("Sonarr_ContentFile_ContentNumbers", string.Join(",", contentFile.Episodes.Value.Select(e => e.ContentNumber)));
            environmentVariables.Add("Sonarr_ContentFile_ContentReleaseDates", string.Join(",", contentFile.Episodes.Value.Select(e => e.ReleaseDate)));
            environmentVariables.Add("Sonarr_ContentFile_ContentTitles", string.Join("|", contentFile.Episodes.Value.Select(e => e.Title)));
            environmentVariables.Add("Sonarr_ContentFile_ContentOverviews", string.Join("|", contentFile.Episodes.Value.Select(e => e.Overview)));
            environmentVariables.Add("Sonarr_ContentFile_Quality", contentFile.Quality.Quality.Name);
            environmentVariables.Add("Sonarr_ContentFile_QualityVersion", contentFile.Quality.Revision.Version.ToString());
            environmentVariables.Add("Sonarr_ContentFile_ReleaseGroup", contentFile.ReleaseGroup ?? string.Empty);
            environmentVariables.Add("Sonarr_ContentFile_SceneName", contentFile.SceneName ?? string.Empty);
            environmentVariables.Add("Sonarr_ContentFile_SourcePath", sourcePath);
            environmentVariables.Add("Sonarr_ContentFile_SourceFolder", Path.GetDirectoryName(sourcePath));
            environmentVariables.Add("Sonarr_Download_Client", message.DownloadClientInfo?.Name ?? string.Empty);
            environmentVariables.Add("Sonarr_Download_Client_Type", message.DownloadClientInfo?.Type ?? string.Empty);
            environmentVariables.Add("Sonarr_Download_Id", message.DownloadId ?? string.Empty);
            environmentVariables.Add("Sonarr_ContentFile_MediaInfo_AudioChannels", MediaInfoFormatter.FormatAudioChannels(contentFile.MediaInfo.PrimaryAudioStream).ToString());
            environmentVariables.Add("Sonarr_ContentFile_MediaInfo_AudioCodec", MediaInfoFormatter.FormatAudioCodec(contentFile.MediaInfo.PrimaryAudioStream, null));
            environmentVariables.Add("Sonarr_ContentFile_MediaInfo_AudioLanguages", contentFile.MediaInfo.AudioStreams?.Select(l => l.Language).Distinct().ConcatToString(" / "));
            environmentVariables.Add("Sonarr_ContentFile_MediaInfo_Languages", contentFile.MediaInfo.AudioStreams?.Select(l => l.Language).ConcatToString(" / "));
            environmentVariables.Add("Sonarr_ContentFile_MediaInfo_Height", contentFile.MediaInfo.Height.ToString());
            environmentVariables.Add("Sonarr_ContentFile_MediaInfo_Width", contentFile.MediaInfo.Width.ToString());
            environmentVariables.Add("Sonarr_ContentFile_MediaInfo_Subtitles", contentFile.MediaInfo.SubtitleStreams?.Select(l => l.Language).ConcatToString(" / "));
            environmentVariables.Add("Sonarr_ContentFile_MediaInfo_VideoCodec", MediaInfoFormatter.FormatVideoCodec(contentFile.MediaInfo, null));
            environmentVariables.Add("Sonarr_ContentFile_MediaInfo_VideoDynamicRangeType", MediaInfoFormatter.FormatVideoDynamicRangeType(contentFile.MediaInfo));
            environmentVariables.Add("Sonarr_ContentFile_CustomFormat", string.Join("|", message.ContentInfo.CustomFormats));
            environmentVariables.Add("Sonarr_ContentFile_CustomFormatScore", message.ContentInfo.CustomFormatScore.ToString());
            environmentVariables.Add("Sonarr_Release_Indexer", message.Release?.Indexer);
            environmentVariables.Add("Sonarr_Release_Size", message.Release?.Size.ToString());
            environmentVariables.Add("Sonarr_Release_Title", message.Release?.Title);
            environmentVariables.Add("Sonarr_Release_ReleaseType", message.Release?.ReleaseType.ToString() ?? string.Empty);

            if (message.OldFiles.Any())
            {
                environmentVariables.Add("Sonarr_DeletedRelativePaths", string.Join("|", message.OldFiles.Select(e => e.EpisodeFile.RelativePath)));
                environmentVariables.Add("Sonarr_DeletedPaths", string.Join("|", message.OldFiles.Select(e => Path.Combine(game.Path, e.EpisodeFile.RelativePath))));
                environmentVariables.Add("Sonarr_DeletedDateAdded", string.Join("|", message.OldFiles.Select(e => e.EpisodeFile.DateAdded)));
                environmentVariables.Add("Sonarr_DeletedRecycleBinPaths", string.Join("|", message.OldFiles.Select(e => e.RecycleBinPath ?? string.Empty)));
            }

            ExecuteScript(environmentVariables);
        }

        public override void OnImportComplete(ImportCompleteMessage message)
        {
            var game = message.Game;
            var contents = message.Contents;
            var contentFiles = message.ContentFiles;
            var sourcePath = message.SourcePath;
            var environmentVariables = new StringDictionary();

            AddInstanceVariables(environmentVariables, "Download");
            AddGameVariables(environmentVariables, game);

            environmentVariables.Add("Sonarr_ContentFile_Ids", string.Join("|", contentFiles.Select(f => f.Id)));
            environmentVariables.Add("Sonarr_ContentFile_Count", message.ContentFiles.Count.ToString());
            environmentVariables.Add("Sonarr_ContentFile_RelativePaths", string.Join("|", contentFiles.Select(f => f.RelativePath)));
            environmentVariables.Add("Sonarr_ContentFile_Paths", string.Join("|", contentFiles.Select(f => Path.Combine(game.Path, f.RelativePath))));
            environmentVariables.Add("Sonarr_ContentFile_ContentIds", string.Join(",", contents.Select(e => e.Id)));
            environmentVariables.Add("Sonarr_ContentFile_PlatformId", contents.First().PlatformId.ToString());
            environmentVariables.Add("Sonarr_ContentFile_ContentNumbers", string.Join(",", contents.Select(e => e.ContentNumber)));
            environmentVariables.Add("Sonarr_ContentFile_ContentReleaseDates", string.Join(",", contents.Select(e => e.ReleaseDate)));
            environmentVariables.Add("Sonarr_ContentFile_ContentTitles", string.Join("|", contents.Select(e => e.Title)));
            environmentVariables.Add("Sonarr_ContentFile_ContentOverviews", string.Join("|", contents.Select(e => e.Overview)));
            environmentVariables.Add("Sonarr_ContentFile_Qualities", string.Join("|", contentFiles.Select(f => f.Quality.Quality.Name)));
            environmentVariables.Add("Sonarr_ContentFile_QualityVersions", string.Join("|", contentFiles.Select(f => f.Quality.Revision.Version)));
            environmentVariables.Add("Sonarr_ContentFile_ReleaseGroups", string.Join("|", contentFiles.Select(f => f.ReleaseGroup)));
            environmentVariables.Add("Sonarr_ContentFile_SceneNames", string.Join("|", contentFiles.Select(f => f.SceneName)));
            environmentVariables.Add("Sonarr_Download_Client", message.DownloadClientInfo?.Name ?? string.Empty);
            environmentVariables.Add("Sonarr_Download_Client_Type", message.DownloadClientInfo?.Type ?? string.Empty);
            environmentVariables.Add("Sonarr_Download_Id", message.DownloadId ?? string.Empty);
            environmentVariables.Add("Sonarr_Release_Group", message.ReleaseGroup ?? string.Empty);
            environmentVariables.Add("Sonarr_Release_Quality", message.ReleaseQuality.Quality.Name);
            environmentVariables.Add("Sonarr_Release_QualityVersion", message.ReleaseQuality.Revision.Version.ToString());
            environmentVariables.Add("Sonarr_Release_Indexer", message.Release?.Indexer ?? string.Empty);
            environmentVariables.Add("Sonarr_Release_Size", message.Release?.Size.ToString() ?? string.Empty);
            environmentVariables.Add("Sonarr_Release_Title", message.Release?.Title ?? string.Empty);

            // Prefer the release type from the release, otherwise use the first imported file (useful for untracked manual imports)
            environmentVariables.Add("Sonarr_Release_ReleaseType", message.Release == null ? message.ContentFiles.First().ReleaseType.ToString() : message.Release.ReleaseType.ToString());
            environmentVariables.Add("Sonarr_SourcePath", sourcePath);
            environmentVariables.Add("Sonarr_SourceFolder", Path.GetDirectoryName(sourcePath));
            environmentVariables.Add("Sonarr_DestinationPath", message.DestinationPath);
            environmentVariables.Add("Sonarr_DestinationFolder", Path.GetDirectoryName(message.DestinationPath));

            ExecuteScript(environmentVariables);
        }

        public override void OnRename(Game game, List<RenamedEpisodeFile> renamedFiles)
        {
            var environmentVariables = new StringDictionary();

            AddInstanceVariables(environmentVariables, "Rename");
            AddGameVariables(environmentVariables, game);

            environmentVariables.Add("Sonarr_ContentFile_Ids", string.Join(",", renamedFiles.Select(e => e.EpisodeFile.Id)));
            environmentVariables.Add("Sonarr_ContentFile_RelativePaths", string.Join("|", renamedFiles.Select(e => e.EpisodeFile.RelativePath)));
            environmentVariables.Add("Sonarr_ContentFile_Paths", string.Join("|", renamedFiles.Select(e => Path.Combine(game.Path, e.EpisodeFile.RelativePath))));
            environmentVariables.Add("Sonarr_ContentFile_PreviousRelativePaths", string.Join("|", renamedFiles.Select(e => e.PreviousRelativePath)));
            environmentVariables.Add("Sonarr_ContentFile_PreviousPaths", string.Join("|", renamedFiles.Select(e => e.PreviousPath)));

            ExecuteScript(environmentVariables);
        }

        public override void OnContentFileDelete(ContentFileDeleteMessage deleteMessage)
        {
            var game = deleteMessage.Game;
            var contentFile = deleteMessage.ContentFile;

            var environmentVariables = new StringDictionary();

            AddInstanceVariables(environmentVariables, "ContentFileDelete");
            AddGameVariables(environmentVariables, game);

            environmentVariables.Add("Sonarr_ContentFile_Id", contentFile.Id.ToString());
            environmentVariables.Add("Sonarr_ContentFile_ContentCount", contentFile.Episodes.Value.Count.ToString());
            environmentVariables.Add("Sonarr_ContentFile_RelativePath", contentFile.RelativePath);
            environmentVariables.Add("Sonarr_ContentFile_Path", Path.Combine(game.Path, contentFile.RelativePath));
            environmentVariables.Add("Sonarr_ContentFile_ContentIds", string.Join(",", contentFile.Episodes.Value.Select(e => e.Id)));
            environmentVariables.Add("Sonarr_ContentFile_PlatformId", contentFile.SeasonNumber.ToString());
            environmentVariables.Add("Sonarr_ContentFile_ContentNumbers", string.Join(",", contentFile.Episodes.Value.Select(e => e.ContentNumber)));
            environmentVariables.Add("Sonarr_ContentFile_ContentReleaseDates", string.Join(",", contentFile.Episodes.Value.Select(e => e.ReleaseDate)));
            environmentVariables.Add("Sonarr_ContentFile_ContentTitles", string.Join("|", contentFile.Episodes.Value.Select(e => e.Title)));
            environmentVariables.Add("Sonarr_ContentFile_ContentOverviews", string.Join("|", contentFile.Episodes.Value.Select(e => e.Overview)));
            environmentVariables.Add("Sonarr_ContentFile_Quality", contentFile.Quality.Quality.Name);
            environmentVariables.Add("Sonarr_ContentFile_QualityVersion", contentFile.Quality.Revision.Version.ToString());
            environmentVariables.Add("Sonarr_ContentFile_ReleaseGroup", contentFile.ReleaseGroup ?? string.Empty);
            environmentVariables.Add("Sonarr_ContentFile_SceneName", contentFile.SceneName ?? string.Empty);
            environmentVariables.Add("Sonarr_ContentFile_DeleteReason", deleteMessage.Reason.ToString());

            ExecuteScript(environmentVariables);
        }

        public override void OnGameAdd(GameAddMessage message)
        {
            var game = message.Game;
            var environmentVariables = new StringDictionary();

            AddInstanceVariables(environmentVariables, "GameAdd");
            AddGameVariables(environmentVariables, game);

            ExecuteScript(environmentVariables);
        }

        public override void OnGameDelete(GameDeleteMessage deleteMessage)
        {
            var game = deleteMessage.Game;
            var environmentVariables = new StringDictionary();

            AddInstanceVariables(environmentVariables, "GameDelete");
            AddGameVariables(environmentVariables, game);

            ExecuteScript(environmentVariables);
        }

        public override void OnHealthIssue(HealthCheck.HealthCheck healthCheck)
        {
            var environmentVariables = new StringDictionary();

            AddInstanceVariables(environmentVariables, "HealthIssue");

            environmentVariables.Add("Sonarr_Health_Issue_Level", Enum.GetName(typeof(HealthCheckResult), healthCheck.Type));
            environmentVariables.Add("Sonarr_Health_Issue_Message", healthCheck.Message);
            environmentVariables.Add("Sonarr_Health_Issue_Type", healthCheck.Source.Name);
            environmentVariables.Add("Sonarr_Health_Issue_Wiki", healthCheck.WikiUrl.ToString() ?? string.Empty);

            ExecuteScript(environmentVariables);
        }

        public override void OnHealthRestored(HealthCheck.HealthCheck previousCheck)
        {
            var environmentVariables = new StringDictionary();

            AddInstanceVariables(environmentVariables, "HealthRestored");

            environmentVariables.Add("Sonarr_Health_Restored_Level", Enum.GetName(typeof(HealthCheckResult), previousCheck.Type));
            environmentVariables.Add("Sonarr_Health_Restored_Message", previousCheck.Message);
            environmentVariables.Add("Sonarr_Health_Restored_Type", previousCheck.Source.Name);
            environmentVariables.Add("Sonarr_Health_Restored_Wiki", previousCheck.WikiUrl.ToString() ?? string.Empty);

            ExecuteScript(environmentVariables);
        }

        public override void OnApplicationUpdate(ApplicationUpdateMessage updateMessage)
        {
            var environmentVariables = new StringDictionary();

            AddInstanceVariables(environmentVariables, "ApplicationUpdate");

            environmentVariables.Add("Sonarr_Update_Message", updateMessage.Message);
            environmentVariables.Add("Sonarr_Update_NewVersion", updateMessage.NewVersion.ToString());
            environmentVariables.Add("Sonarr_Update_PreviousVersion", updateMessage.PreviousVersion.ToString());

            ExecuteScript(environmentVariables);
        }

        public override void OnManualInteractionRequired(ManualInteractionRequiredMessage message)
        {
            var game = message.Game;
            var environmentVariables = new StringDictionary();

            AddInstanceVariables(environmentVariables, "ManualInteractionRequired");

            AddGameVariables(environmentVariables, game);

            environmentVariables.Add("Sonarr_Download_Client", message.DownloadClientInfo?.Name ?? string.Empty);
            environmentVariables.Add("Sonarr_Download_Client_Type", message.DownloadClientInfo?.Type ?? string.Empty);
            environmentVariables.Add("Sonarr_Download_Id", message.DownloadId ?? string.Empty);
            environmentVariables.Add("Sonarr_Download_Size", message.TrackedDownload.DownloadItem?.TotalSize.ToString() ?? string.Empty);
            environmentVariables.Add("Sonarr_Download_Title", message.TrackedDownload.DownloadItem?.Title ?? string.Empty);

            ExecuteScript(environmentVariables);
        }

        public override ValidationResult Test()
        {
            var failures = new List<ValidationFailure>();

            if (!_diskProvider.FileExists(Settings.Path))
            {
                failures.Add(new NzbDroneValidationFailure("Path", _localizationService.GetLocalizedString("NotificationsCustomScriptValidationFileDoesNotExist")));
            }

            if (failures.Empty())
            {
                try
                {
                    var environmentVariables = new StringDictionary();
                    environmentVariables.Add("Sonarr_EventType", "Test");
                    environmentVariables.Add("Sonarr_InstanceName", _configFileProvider.InstanceName);
                    environmentVariables.Add("Sonarr_ApplicationUrl", _configService.ApplicationUrl);

                    var processOutput = ExecuteScript(environmentVariables);

                    if (processOutput.ExitCode != 0)
                    {
                        failures.Add(new NzbDroneValidationFailure(string.Empty, $"Script exited with code: {processOutput.ExitCode}"));
                    }
                }
                catch (Exception ex)
                {
                    _logger.Error(ex);
                    failures.Add(new NzbDroneValidationFailure(string.Empty, ex.Message));
                }
            }

            return new ValidationResult(failures);
        }

        private ProcessOutput ExecuteScript(StringDictionary environmentVariables)
        {
            _logger.Debug("Executing external script: {0}", Settings.Path);

            var processOutput = _processProvider.StartAndCapture(Settings.Path, Settings.Arguments, environmentVariables);

            _logger.Debug("Executed external script: {0} - Status: {1}", Settings.Path, processOutput.ExitCode);
            _logger.Debug("Script Output: \r\n{0}", string.Join("\r\n", processOutput.Lines));

            return processOutput;
        }

        private bool ValidatePathParent(string possibleParent, string path)
        {
            return possibleParent.IsParentPath(path);
        }

        private List<string> GetTagLabels(Game game)
        {
            if (game == null)
            {
                return new List<string>();
            }

            return _tagRepository.GetTags(game.Tags)
                .Select(s => s.Label)
                .Where(l => l.IsNotNullOrWhiteSpace())
                .OrderBy(l => l)
                .ToList();
        }

        private void AddInstanceVariables(StringDictionary environmentVariables, string eventType)
        {
            environmentVariables.Add("Sonarr_EventType", eventType);
            environmentVariables.Add("Sonarr_InstanceName", _configFileProvider.InstanceName);
            environmentVariables.Add("Sonarr_ApplicationUrl", _configService.ApplicationUrl);
        }

        private void AddGameVariables(StringDictionary environmentVariables, Game game)
        {
            if (game == null)
            {
                return;
            }

            environmentVariables.Add("Sonarr_Game_Id", game.Id.ToString());
            environmentVariables.Add("Sonarr_Game_Title", game.Title);
            environmentVariables.Add("Sonarr_Game_TitleSlug", game.TitleSlug);
            environmentVariables.Add("Sonarr_Game_Path", game.Path);
            environmentVariables.Add("Sonarr_Game_TvdbId", game.TvdbId.ToString());
            environmentVariables.Add("Sonarr_Game_TvMazeId", game.TvMazeId.ToString());
            environmentVariables.Add("Sonarr_Game_TmdbId", game.TmdbId.ToString());
            environmentVariables.Add("Sonarr_Game_ImdbId", game.ImdbId ?? string.Empty);
            environmentVariables.Add("Sonarr_Game_Year", game.Year.ToString());
            environmentVariables.Add("Sonarr_Game_OriginalCountry", game.OriginalCountry);
            environmentVariables.Add("Sonarr_Game_OriginalLanguage", IsoLanguages.Get(game.OriginalLanguage).ThreeLetterCode);
            environmentVariables.Add("Sonarr_Game_Genres", string.Join("|", game.Genres));
            environmentVariables.Add("Sonarr_Game_Tags", string.Join("|", GetTagLabels(game)));
        }
    }
}
