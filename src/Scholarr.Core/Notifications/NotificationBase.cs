using System;
using System.Collections.Generic;
using FluentValidation.Results;
using Scholarr.Core.Books;
using Scholarr.Core.MediaFiles;
using Scholarr.Core.ThingiProvider;

namespace Scholarr.Core.Notifications
{
    public abstract class NotificationBase<TSettings> : INotification
        where TSettings : IProviderConfig, new()
    {
        protected const string WORK_GRABBED_TITLE = "Work Grabbed";
        protected const string WORK_DOWNLOADED_TITLE = "Work Downloaded";
        protected const string RESEARCHER_ADDED_TITLE = "Researcher Added";
        protected const string RESEARCHER_DELETED_TITLE = "Researcher Deleted";
        protected const string WORK_DELETED_TITLE = "Work Deleted";
        protected const string WORK_FILE_DELETED_TITLE = "Work File Deleted";
        protected const string HEALTH_ISSUE_TITLE = "Health Check Failure";
        protected const string DOWNLOAD_FAILURE_TITLE = "Download Failed";
        protected const string IMPORT_FAILURE_TITLE = "Import Failed";
        protected const string WORK_RETAGGED_TITLE = "Work File Tags Updated";
        protected const string APPLICATION_UPDATE_TITLE = "Application Updated";

        protected const string WORK_GRABBED_TITLE_BRANDED = "Scholarr - " + WORK_GRABBED_TITLE;
        protected const string WORK_DOWNLOADED_TITLE_BRANDED = "Scholarr - " + WORK_DOWNLOADED_TITLE;
        protected const string RESEARCHER_ADDED_TITLE_BRANDED = "Scholarr - " + RESEARCHER_ADDED_TITLE;
        protected const string RESEARCHER_DELETED_TITlE_BRANDED = "Scholarr - " + RESEARCHER_DELETED_TITLE;
        protected const string WORK_DELETED_TITLE_BRANDED = "Scholarr - " + WORK_DELETED_TITLE;
        protected const string WORK_FILE_DELETED_TITLE_BRANDED = "Scholarr - " + WORK_FILE_DELETED_TITLE;
        protected const string HEALTH_ISSUE_TITLE_BRANDED = "Scholarr - " + HEALTH_ISSUE_TITLE;
        protected const string DOWNLOAD_FAILURE_TITLE_BRANDED = "Scholarr - " + DOWNLOAD_FAILURE_TITLE;
        protected const string IMPORT_FAILURE_TITLE_BRANDED = "Scholarr - " + IMPORT_FAILURE_TITLE;
        protected const string WORK_RETAGGED_TITLE_BRANDED = "Scholarr - " + WORK_RETAGGED_TITLE;
        protected const string APPLICATION_UPDATE_TITLE_BRANDED = "Scholarr - " + APPLICATION_UPDATE_TITLE;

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

        public virtual void OnReleaseImport(WorkDownloadMessage message)
        {
        }

        public virtual void OnRename(Researcher researcher, List<RenamedWorkFile> renamedFiles)
        {
        }

        public virtual void OnResearcherAdded(Researcher researcher)
        {
        }

        public virtual void OnResearcherDelete(ResearcherDeleteMessage deleteMessage)
        {
        }

        public virtual void OnWorkDelete(WorkDeleteMessage deleteMessage)
        {
        }

        public virtual void OnWorkFileDelete(WorkFileDeleteMessage deleteMessage)
        {
        }

        public virtual void OnHealthIssue(HealthCheck.HealthCheck healthCheck)
        {
        }

        public virtual void OnDownloadFailure(DownloadFailedMessage message)
        {
        }

        public virtual void OnImportFailure(WorkDownloadMessage message)
        {
        }

        public virtual void OnApplicationUpdate(ApplicationUpdateMessage updateMessage)
        {
        }

        public virtual void ProcessQueue()
        {
        }

        public bool SupportsOnGrab => HasConcreteImplementation("OnGrab");
        public bool SupportsOnRename => HasConcreteImplementation("OnRename");
        public bool SupportsOnResearcherAdded => HasConcreteImplementation("OnResearcherAdded");
        public bool SupportsOnResearcherDelete => HasConcreteImplementation("OnResearcherDelete");
        public bool SupportsOnWorkDelete => HasConcreteImplementation("OnWorkDelete");
        public bool SupportsOnWorkFileDelete => HasConcreteImplementation("OnWorkFileDelete");
        public bool SupportsOnWorkFileDeleteForUpgrade => SupportsOnWorkFileDelete;
        public bool SupportsOnReleaseImport => HasConcreteImplementation("OnReleaseImport");
        public bool SupportsOnUpgrade => SupportsOnReleaseImport;
        public bool SupportsOnHealthIssue => HasConcreteImplementation("OnHealthIssue");
        public bool SupportsOnDownloadFailure => HasConcreteImplementation("OnDownloadFailure");
        public bool SupportsOnImportFailure => HasConcreteImplementation("OnImportFailure");
        public bool SupportsOnApplicationUpdate => HasConcreteImplementation("OnApplicationUpdate");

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
