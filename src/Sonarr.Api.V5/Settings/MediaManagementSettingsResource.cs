using NzbDrone.Core.Configuration;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.ContentImport;
using NzbDrone.Core.Qualities;
using Sonarr.Http.REST;

namespace Sonarr.Api.V5.Settings;

public class MediaManagementSettingsResource : RestResource
{
    public bool AutoUnmonitorPreviouslyDownloadedContents { get; set; }
    public string? RecycleBin { get; set; }
    public int? RecycleBinCleanupDays { get; set; }
    public ProperDownloadTypes DownloadPropersAndRepacks { get; set; }
    public bool CreateEmptyGameFolders { get; set; }
    public bool DeleteEmptyFolders { get; set; }
    public FileDateType FileDate { get; set; }
    public RescanAfterRefreshType RescanAfterRefresh { get; set; }

    public bool SetPermissionsLinux { get; set; }
    public string? ChmodFolder { get; set; }
    public string? ChownGroup { get; set; }

    public EpisodeTitleRequiredType ContentTitleRequired { get; set; }
    public bool SkipFreeSpaceCheckWhenGrabbing { get; set; }
    public bool SkipFreeSpaceCheckWhenImporting { get; set; }
    public int? MinimumFreeSpaceWhenImporting { get; set; }
    public bool CopyUsingHardlinks { get; set; }
    public bool UseScriptImport { get; set; }
    public string? ScriptImportPath { get; set; }
    public bool EnableMediaInfo { get; set; }
    public string? UserRejectedExtensions { get; set; }
    public SeasonPackUpgradeType SeasonPackUpgrade { get; set; }
    public double? SeasonPackUpgradeThreshold { get; set; }
}

public static class MediaManagementConfigResourceMapper
{
    public static MediaManagementSettingsResource ToResource(IConfigService model)
    {
        return new MediaManagementSettingsResource
        {
            AutoUnmonitorPreviouslyDownloadedContents = model.AutoUnmonitorPreviouslyDownloadedContents,
            RecycleBin = model.RecycleBin,
            RecycleBinCleanupDays = model.RecycleBinCleanupDays,
            DownloadPropersAndRepacks = model.DownloadPropersAndRepacks,
            CreateEmptyGameFolders = model.CreateEmptyGameFolders,
            DeleteEmptyFolders = model.DeleteEmptyFolders,
            FileDate = model.FileDate,
            RescanAfterRefresh = model.RescanAfterRefresh,

            SetPermissionsLinux = model.SetPermissionsLinux,
            ChmodFolder = model.ChmodFolder,
            ChownGroup = model.ChownGroup,

            ContentTitleRequired = model.ContentTitleRequired,
            SkipFreeSpaceCheckWhenImporting = model.SkipFreeSpaceCheckWhenImporting,
            SkipFreeSpaceCheckWhenGrabbing = model.SkipFreeSpaceCheckWhenGrabbing,
            MinimumFreeSpaceWhenImporting = model.MinimumFreeSpaceWhenImporting,
            CopyUsingHardlinks = model.CopyUsingHardlinks,
            UseScriptImport = model.UseScriptImport,
            ScriptImportPath = model.ScriptImportPath,
            EnableMediaInfo = model.EnableMediaInfo,
            UserRejectedExtensions = model.UserRejectedExtensions,
            SeasonPackUpgrade = model.SeasonPackUpgrade,
            SeasonPackUpgradeThreshold = model.SeasonPackUpgradeThreshold
        };
    }
}
