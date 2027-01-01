using System;
using System.Collections.Generic;
using FluentValidation.Results;
using NzbDrone.Common.EnvironmentInfo;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.ThingiProvider;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Notifications
{
    public abstract class NotificationBase<TSettings> : INotification
        where TSettings : NotificationSettingsBase<TSettings>, new()
    {
        protected const string CONTENT_GRABBED_TITLE = "Content Grabbed";
        protected const string CONTENT_DOWNLOADED_TITLE = "Content Downloaded";
        protected const string IMPORT_COMPLETE_TITLE = "Import Complete";
        protected const string CONTENT_DELETED_TITLE = "Content Deleted";
        protected const string GAME_ADDED_TITLE = "Game Added";
        protected const string GAME_DELETED_TITLE = "Game Deleted";
        protected const string HEALTH_ISSUE_TITLE = "Health Check Failure";
        protected const string HEALTH_RESTORED_TITLE = "Health Check Restored";
        protected const string MANUAL_INTERACTION_REQUIRED_TITLE = "Manual Interaction";

        protected static readonly string CONTENT_GRABBED_TITLE_BRANDED = $"{BuildInfo.AppName} - {CONTENT_GRABBED_TITLE}";
        protected static readonly string CONTENT_DOWNLOADED_TITLE_BRANDED = $"{BuildInfo.AppName} - {CONTENT_DOWNLOADED_TITLE}";
        protected static readonly string IMPORT_COMPLETE_TITLE_BRANDED = $"{BuildInfo.AppName} - {IMPORT_COMPLETE_TITLE}";
        protected static readonly string CONTENT_DELETED_TITLE_BRANDED = $"{BuildInfo.AppName} - {CONTENT_DELETED_TITLE}";
        protected static readonly string GAME_ADDED_TITLE_BRANDED = $"{BuildInfo.AppName} - {GAME_ADDED_TITLE}";
        protected static readonly string GAME_DELETED_TITLE_BRANDED = $"{BuildInfo.AppName} - {GAME_DELETED_TITLE}";
        protected static readonly string HEALTH_ISSUE_TITLE_BRANDED = $"{BuildInfo.AppName} - {HEALTH_ISSUE_TITLE}";
        protected static readonly string HEALTH_RESTORED_TITLE_BRANDED = $"{BuildInfo.AppName} - {HEALTH_RESTORED_TITLE}";
        protected static readonly string MANUAL_INTERACTION_REQUIRED_TITLE_BRANDED = $"{BuildInfo.AppName} - {MANUAL_INTERACTION_REQUIRED_TITLE}";

        public abstract string Name { get; }

        public Type ConfigContract => typeof(TSettings);

        public virtual ProviderMessage Message => null;

        public IEnumerable<ProviderDefinition> DefaultDefinitions => new List<ProviderDefinition>();

        public ProviderDefinition Definition { get; set; }
        public abstract ValidationResult Test();

        public abstract string Link { get; }

        public virtual void OnGrab(GrabMessage grabMessage)
        {
        }

        public virtual void OnDownload(DownloadMessage message)
        {
        }

        public virtual void OnImportComplete(ImportCompleteMessage message)
        {
        }

        public virtual void OnRename(Game game, List<RenamedContentFile> renamedFiles)
        {
        }

        public virtual void OnContentFileDelete(ContentFileDeleteMessage deleteMessage)
        {
        }

        public virtual void OnGameAdd(GameAddMessage message)
        {
        }

        public virtual void OnGameDelete(GameDeleteMessage deleteMessage)
        {
        }

        public virtual void OnHealthIssue(HealthCheck.HealthCheck healthCheck)
        {
        }

        public virtual void OnHealthRestored(HealthCheck.HealthCheck previousCheck)
        {
        }

        public virtual void OnManualInteractionRequired(ManualInteractionRequiredMessage message)
        {
        }

        public bool SupportsOnGrab => HasConcreteImplementation(nameof(OnGrab));
        public bool SupportsOnRename => HasConcreteImplementation(nameof(OnRename));
        public bool SupportsOnDownload => HasConcreteImplementation(nameof(OnDownload));
        public bool SupportsOnUpgrade => SupportsOnDownload;
        public bool SupportsOnImportComplete => HasConcreteImplementation(nameof(OnImportComplete));
        public bool SupportsOnGameAdd => HasConcreteImplementation(nameof(OnGameAdd));
        public bool SupportsOnGameDelete => HasConcreteImplementation(nameof(OnGameDelete));
        public bool SupportsOnContentFileDelete => HasConcreteImplementation(nameof(OnContentFileDelete));
        public bool SupportsOnContentFileDeleteForUpgrade => SupportsOnContentFileDelete;
        public bool SupportsOnHealthIssue => HasConcreteImplementation(nameof(OnHealthIssue));
        public bool SupportsOnHealthRestored => HasConcreteImplementation(nameof(OnHealthRestored));
        public bool SupportsOnManualInteractionRequired => HasConcreteImplementation(nameof(OnManualInteractionRequired));

        protected TSettings Settings => (TSettings)Definition.Settings;

        public override string ToString()
        {
            return GetType().Name;
        }

        public virtual object RequestAction(string action, IDictionary<string, string> query)
        {
            return null;
        }

        private bool HasConcreteImplementation(string methodName)
        {
            var method = GetType().GetMethod(methodName);

            if (method == null)
            {
                throw new MissingMethodException(GetType().Name, Name);
            }

            return !method.DeclaringType.IsAbstract;
        }
    }
}
