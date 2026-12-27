using Scholarr.Core.ThingiProvider;

namespace Scholarr.Core.Notifications
{
    public class NotificationDefinition : ProviderDefinition
    {
        public bool OnGrab { get; set; }
        public bool OnReleaseImport { get; set; }
        public bool OnUpgrade { get; set; }
        public bool OnRename { get; set; }
        public bool OnResearcherAdded { get; set; }
        public bool OnResearcherDelete { get; set; }
        public bool OnWorkDelete { get; set; }
        public bool OnWorkFileDelete { get; set; }
        public bool OnWorkFileDeleteForUpgrade { get; set; }
        public bool OnHealthIssue { get; set; }
        public bool OnDownloadFailure { get; set; }
        public bool OnImportFailure { get; set; }
        public bool OnApplicationUpdate { get; set; }
        public bool SupportsOnGrab { get; set; }
        public bool SupportsOnReleaseImport { get; set; }
        public bool SupportsOnUpgrade { get; set; }
        public bool SupportsOnRename { get; set; }
        public bool SupportsOnResearcherAdded { get; set; }
        public bool SupportsOnResearcherDelete { get; set; }
        public bool SupportsOnWorkDelete { get; set; }
        public bool SupportsOnWorkFileDelete { get; set; }
        public bool SupportsOnWorkFileDeleteForUpgrade { get; set; }
        public bool SupportsOnHealthIssue { get; set; }
        public bool IncludeHealthWarnings { get; set; }
        public bool SupportsOnDownloadFailure { get; set; }
        public bool SupportsOnImportFailure { get; set; }
        public bool SupportsOnApplicationUpdate { get; set; }

        public override bool Enable => OnGrab || OnReleaseImport || (OnReleaseImport && OnUpgrade) || OnRename || OnResearcherAdded || OnResearcherDelete || OnWorkDelete || OnWorkFileDelete || OnWorkFileDeleteForUpgrade || OnHealthIssue || OnDownloadFailure || OnImportFailure || OnApplicationUpdate;
    }
}
