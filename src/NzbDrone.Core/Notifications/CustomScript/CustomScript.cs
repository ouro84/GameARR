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
using NzbDrone.Core.Platforms;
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
        private readonly IPlatformPathService _platformPathService;
        private readonly Logger _logger;

        public CustomScript(IConfigFileProvider configFileProvider,
            IConfigService configService,
            IDiskProvider diskProvider,
            IProcessProvider processProvider,
            ITagRepository tagRepository,
            ILocalizationService localizationService,
            IPlatformPathService platformPathService,
            Logger logger)
        {
            _configFileProvider = configFileProvider;
            _configService = configService;
            _diskProvider = diskProvider;
            _processProvider = processProvider;
            _tagRepository = tagRepository;
            _localizationService = localizationService;
            _platformPathService = platformPathService;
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

            environmentVariables.Add("GameARR_Release_ContentCount", remoteContent.Contents.Count.ToString());
            environmentVariables.Add("GameARR_Release_PlatformId", remoteContent.Contents.First().PlatformId.ToString());
            environmentVariables.Add("GameARR_Release_ContentNumbers", string.Join(",", remoteContent.Contents.Select(e => e.ContentNumber)));
            environmentVariables.Add("GameARR_Release_ContentReleaseDates", string.Join(",", remoteContent.Contents.Select(e => e.ReleaseDate)));
            environmentVariables.Add("GameARR_Release_ContentTitles", string.Join("|", remoteContent.Contents.Select(e => e.Title)));
            environmentVariables.Add("GameARR_Release_ContentOverviews", string.Join("|", remoteContent.Contents.Select(e => e.Overview)));
            environmentVariables.Add("GameARR_Release_Title", remoteContent.Release.Title);
            environmentVariables.Add("GameARR_Release_Indexer", remoteContent.Release.Indexer ?? string.Empty);
            environmentVariables.Add("GameARR_Release_Size", remoteContent.Release.Size.ToString());
            environmentVariables.Add("GameARR_Release_Criteria", remoteContent.ParsedContentInfo.Criteria.GetSummary());
            environmentVariables.Add("GameARR_Release_ReleaseGroup", releaseGroup ?? string.Empty);
            environmentVariables.Add("GameARR_Release_IndexerFlags", remoteContent.Release.IndexerFlags.ToString());
            environmentVariables.Add("GameARR_Download_Client", message.DownloadClientName ?? string.Empty);
            environmentVariables.Add("GameARR_Download_Client_Type", message.DownloadClientType ?? string.Empty);
            environmentVariables.Add("GameARR_Download_Id", message.DownloadId ?? string.Empty);
            environmentVariables.Add("GameARR_Release_CustomFormat", string.Join("|", remoteContent.CustomFormats));
            environmentVariables.Add("GameARR_Release_CustomFormatScore", remoteContent.CustomFormatScore.ToString());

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

            environmentVariables.Add("GameARR_IsUpgrade", message.OldFiles.Any().ToString());
            environmentVariables.Add("GameARR_ContentFile_Id", contentFile.Id.ToString());
            environmentVariables.Add("GameARR_ContentFile_ContentCount", contentFile.Contents.Value.Count.ToString());
            environmentVariables.Add("GameARR_ContentFile_RelativePath", contentFile.RelativePath);
            environmentVariables.Add("GameARR_ContentFile_Path", _platformPathService.GetPath(contentFile));
            environmentVariables.Add("GameARR_ContentFile_ContentIds", string.Join(",", contentFile.Contents.Value.Select(e => e.Id)));
            environmentVariables.Add("GameARR_ContentFile_PlatformId", contentFile.PlatformId.ToString());
            environmentVariables.Add("GameARR_ContentFile_ContentNumbers", string.Join(",", contentFile.Contents.Value.Select(e => e.ContentNumber)));
            environmentVariables.Add("GameARR_ContentFile_ContentReleaseDates", string.Join(",", contentFile.Contents.Value.Select(e => e.ReleaseDate)));
            environmentVariables.Add("GameARR_ContentFile_ContentTitles", string.Join("|", contentFile.Contents.Value.Select(e => e.Title)));
            environmentVariables.Add("GameARR_ContentFile_ContentOverviews", string.Join("|", contentFile.Contents.Value.Select(e => e.Overview)));
            environmentVariables.Add("GameARR_ContentFile_Criteria", contentFile.Criteria?.GetSummary() ?? string.Empty);
            environmentVariables.Add("GameARR_ContentFile_ReleaseGroup", contentFile.ReleaseGroup ?? string.Empty);
            environmentVariables.Add("GameARR_ContentFile_SceneName", contentFile.SceneName ?? string.Empty);
            environmentVariables.Add("GameARR_ContentFile_Languages", string.Join("|", contentFile.Languages));
            environmentVariables.Add("GameARR_ContentFile_SourcePath", sourcePath);
            environmentVariables.Add("GameARR_ContentFile_SourceFolder", Path.GetDirectoryName(sourcePath));
            environmentVariables.Add("GameARR_Download_Client", message.DownloadClientInfo?.Name ?? string.Empty);
            environmentVariables.Add("GameARR_Download_Client_Type", message.DownloadClientInfo?.Type ?? string.Empty);
            environmentVariables.Add("GameARR_Download_Id", message.DownloadId ?? string.Empty);
            environmentVariables.Add("GameARR_ContentFile_CustomFormat", string.Join("|", message.ContentInfo.CustomFormats));
            environmentVariables.Add("GameARR_ContentFile_CustomFormatScore", message.ContentInfo.CustomFormatScore.ToString());
            environmentVariables.Add("GameARR_Release_Indexer", message.Release?.Indexer);
            environmentVariables.Add("GameARR_Release_Size", message.Release?.Size.ToString());
            environmentVariables.Add("GameARR_Release_Title", message.Release?.Title);

            if (message.OldFiles.Any())
            {
                environmentVariables.Add("GameARR_DeletedRelativePaths", string.Join("|", message.OldFiles.Select(e => e.ContentFile.RelativePath)));
                environmentVariables.Add("GameARR_DeletedPaths", string.Join("|", message.OldFiles.Select(e => _platformPathService.GetPath(e.ContentFile))));
                environmentVariables.Add("GameARR_DeletedDateAdded", string.Join("|", message.OldFiles.Select(e => e.ContentFile.DateAdded)));
                environmentVariables.Add("GameARR_DeletedRecycleBinPaths", string.Join("|", message.OldFiles.Select(e => e.RecycleBinPath ?? string.Empty)));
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

            environmentVariables.Add("GameARR_ContentFile_Ids", string.Join("|", contentFiles.Select(f => f.Id)));
            environmentVariables.Add("GameARR_ContentFile_Count", message.ContentFiles.Count.ToString());
            environmentVariables.Add("GameARR_ContentFile_RelativePaths", string.Join("|", contentFiles.Select(f => f.RelativePath)));
            environmentVariables.Add("GameARR_ContentFile_Paths", string.Join("|", contentFiles.Select(f => _platformPathService.GetPath(f))));
            environmentVariables.Add("GameARR_ContentFile_ContentIds", string.Join(",", contents.Select(e => e.Id)));
            environmentVariables.Add("GameARR_ContentFile_PlatformId", contents.First().PlatformId.ToString());
            environmentVariables.Add("GameARR_ContentFile_ContentNumbers", string.Join(",", contents.Select(e => e.ContentNumber)));
            environmentVariables.Add("GameARR_ContentFile_ContentReleaseDates", string.Join(",", contents.Select(e => e.ReleaseDate)));
            environmentVariables.Add("GameARR_ContentFile_ContentTitles", string.Join("|", contents.Select(e => e.Title)));
            environmentVariables.Add("GameARR_ContentFile_ContentOverviews", string.Join("|", contents.Select(e => e.Overview)));
            environmentVariables.Add("GameARR_ContentFile_Criteria", string.Join("|", contentFiles.Select(f => f.Criteria?.GetSummary())));
            environmentVariables.Add("GameARR_ContentFile_ReleaseGroups", string.Join("|", contentFiles.Select(f => f.ReleaseGroup)));
            environmentVariables.Add("GameARR_ContentFile_SceneNames", string.Join("|", contentFiles.Select(f => f.SceneName)));
            environmentVariables.Add("GameARR_Download_Client", message.DownloadClientInfo?.Name ?? string.Empty);
            environmentVariables.Add("GameARR_Download_Client_Type", message.DownloadClientInfo?.Type ?? string.Empty);
            environmentVariables.Add("GameARR_Download_Id", message.DownloadId ?? string.Empty);
            environmentVariables.Add("GameARR_Release_Group", message.ReleaseGroup ?? string.Empty);
            environmentVariables.Add("GameARR_Release_Criteria", message.Criteria?.GetSummary() ?? string.Empty);
            environmentVariables.Add("GameARR_Release_Indexer", message.Release?.Indexer ?? string.Empty);
            environmentVariables.Add("GameARR_Release_Size", message.Release?.Size.ToString() ?? string.Empty);
            environmentVariables.Add("GameARR_Release_Title", message.Release?.Title ?? string.Empty);

            environmentVariables.Add("GameARR_SourcePath", sourcePath);
            environmentVariables.Add("GameARR_SourceFolder", Path.GetDirectoryName(sourcePath));
            environmentVariables.Add("GameARR_DestinationPath", message.DestinationPath);
            environmentVariables.Add("GameARR_DestinationFolder", Path.GetDirectoryName(message.DestinationPath));

            ExecuteScript(environmentVariables);
        }

        public override void OnRename(Game game, List<RenamedContentFile> renamedFiles)
        {
            var environmentVariables = new StringDictionary();

            AddInstanceVariables(environmentVariables, "Rename");
            AddGameVariables(environmentVariables, game);

            environmentVariables.Add("GameARR_ContentFile_Ids", string.Join(",", renamedFiles.Select(e => e.ContentFile.Id)));
            environmentVariables.Add("GameARR_ContentFile_RelativePaths", string.Join("|", renamedFiles.Select(e => e.ContentFile.RelativePath)));
            environmentVariables.Add("GameARR_ContentFile_Paths", string.Join("|", renamedFiles.Select(e => _platformPathService.GetPath(e.ContentFile))));
            environmentVariables.Add("GameARR_ContentFile_PreviousRelativePaths", string.Join("|", renamedFiles.Select(e => e.PreviousRelativePath)));
            environmentVariables.Add("GameARR_ContentFile_PreviousPaths", string.Join("|", renamedFiles.Select(e => e.PreviousPath)));

            ExecuteScript(environmentVariables);
        }

        public override void OnContentFileDelete(ContentFileDeleteMessage deleteMessage)
        {
            var game = deleteMessage.Game;
            var contentFile = deleteMessage.ContentFile;

            var environmentVariables = new StringDictionary();

            AddInstanceVariables(environmentVariables, "ContentFileDelete");
            AddGameVariables(environmentVariables, game);

            environmentVariables.Add("GameARR_ContentFile_Id", contentFile.Id.ToString());
            environmentVariables.Add("GameARR_ContentFile_ContentCount", contentFile.Contents.Value.Count.ToString());
            environmentVariables.Add("GameARR_ContentFile_RelativePath", contentFile.RelativePath);
            environmentVariables.Add("GameARR_ContentFile_Path", _platformPathService.GetPath(contentFile));
            environmentVariables.Add("GameARR_ContentFile_ContentIds", string.Join(",", contentFile.Contents.Value.Select(e => e.Id)));
            environmentVariables.Add("GameARR_ContentFile_PlatformId", contentFile.PlatformId.ToString());
            environmentVariables.Add("GameARR_ContentFile_ContentNumbers", string.Join(",", contentFile.Contents.Value.Select(e => e.ContentNumber)));
            environmentVariables.Add("GameARR_ContentFile_ContentReleaseDates", string.Join(",", contentFile.Contents.Value.Select(e => e.ReleaseDate)));
            environmentVariables.Add("GameARR_ContentFile_ContentTitles", string.Join("|", contentFile.Contents.Value.Select(e => e.Title)));
            environmentVariables.Add("GameARR_ContentFile_ContentOverviews", string.Join("|", contentFile.Contents.Value.Select(e => e.Overview)));
            environmentVariables.Add("GameARR_ContentFile_Criteria", contentFile.Criteria?.GetSummary() ?? string.Empty);
            environmentVariables.Add("GameARR_ContentFile_ReleaseGroup", contentFile.ReleaseGroup ?? string.Empty);
            environmentVariables.Add("GameARR_ContentFile_SceneName", contentFile.SceneName ?? string.Empty);
            environmentVariables.Add("GameARR_ContentFile_DeleteReason", deleteMessage.Reason.ToString());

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

            if (deleteMessage.ContentFiles.Any())
            {
                environmentVariables.Add("GameARR_DeletedRelativePaths", string.Join("|", deleteMessage.ContentFiles.Select(e => e.RelativePath)));
                environmentVariables.Add("GameARR_DeletedPaths", string.Join("|", deleteMessage.ContentFiles.Select(e => _platformPathService.GetPath(e))));
            }

            ExecuteScript(environmentVariables);
        }

        public override void OnHealthIssue(HealthCheck.HealthCheck healthCheck)
        {
            var environmentVariables = new StringDictionary();

            AddInstanceVariables(environmentVariables, "HealthIssue");

            environmentVariables.Add("GameARR_Health_Issue_Level", Enum.GetName(typeof(HealthCheckResult), healthCheck.Type));
            environmentVariables.Add("GameARR_Health_Issue_Message", healthCheck.Message);
            environmentVariables.Add("GameARR_Health_Issue_Type", healthCheck.Source.Name);
            environmentVariables.Add("GameARR_Health_Issue_Wiki", healthCheck.WikiUrl.ToString() ?? string.Empty);

            ExecuteScript(environmentVariables);
        }

        public override void OnHealthRestored(HealthCheck.HealthCheck previousCheck)
        {
            var environmentVariables = new StringDictionary();

            AddInstanceVariables(environmentVariables, "HealthRestored");

            environmentVariables.Add("GameARR_Health_Restored_Level", Enum.GetName(typeof(HealthCheckResult), previousCheck.Type));
            environmentVariables.Add("GameARR_Health_Restored_Message", previousCheck.Message);
            environmentVariables.Add("GameARR_Health_Restored_Type", previousCheck.Source.Name);
            environmentVariables.Add("GameARR_Health_Restored_Wiki", previousCheck.WikiUrl.ToString() ?? string.Empty);

            ExecuteScript(environmentVariables);
        }

        public override void OnManualInteractionRequired(ManualInteractionRequiredMessage message)
        {
            var game = message.Game;
            var environmentVariables = new StringDictionary();

            AddInstanceVariables(environmentVariables, "ManualInteractionRequired");

            AddGameVariables(environmentVariables, game);

            environmentVariables.Add("GameARR_Download_Client", message.DownloadClientInfo?.Name ?? string.Empty);
            environmentVariables.Add("GameARR_Download_Client_Type", message.DownloadClientInfo?.Type ?? string.Empty);
            environmentVariables.Add("GameARR_Download_Id", message.DownloadId ?? string.Empty);
            environmentVariables.Add("GameARR_Download_Size", message.TrackedDownload.DownloadItem?.TotalSize.ToString() ?? string.Empty);
            environmentVariables.Add("GameARR_Download_Title", message.TrackedDownload.DownloadItem?.Title ?? string.Empty);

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
                    environmentVariables.Add("GameARR_EventType", "Test");
                    environmentVariables.Add("GameARR_InstanceName", _configFileProvider.InstanceName);
                    environmentVariables.Add("GameARR_ApplicationUrl", _configService.ApplicationUrl);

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
            environmentVariables.Add("GameARR_EventType", eventType);
            environmentVariables.Add("GameARR_InstanceName", _configFileProvider.InstanceName);
            environmentVariables.Add("GameARR_ApplicationUrl", _configService.ApplicationUrl);
        }

        private void AddGameVariables(StringDictionary environmentVariables, Game game)
        {
            if (game == null)
            {
                return;
            }

            environmentVariables.Add("GameARR_Game_Id", game.Id.ToString());
            environmentVariables.Add("GameARR_Game_Title", game.Title);
            environmentVariables.Add("GameARR_Game_TitleSlug", game.TitleSlug);
            environmentVariables.Add("GameARR_Game_IgdbId", game.IgdbId.ToString());
            environmentVariables.Add("GameARR_Game_Year", game.Year.ToString());
            environmentVariables.Add("GameARR_Game_Genres", string.Join("|", game.Genres));
            environmentVariables.Add("GameARR_Game_Tags", string.Join("|", GetTagLabels(game)));
        }
    }
}
