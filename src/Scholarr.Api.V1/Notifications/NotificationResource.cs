using Scholarr.Core.Notifications;

namespace Scholarr.Api.V1.Notifications
{
    public class NotificationResource : ProviderResource<NotificationResource>
    {
        public string Link { get; set; }
        public bool OnGrab { get; set; }
        public bool OnReleaseImport { get; set; }
        public bool OnUpgrade { get; set; }
        public bool OnRename { get; set; }
        public bool OnAuthorAdded { get; set; }
        public bool OnAuthorDelete { get; set; }
        public bool OnBookDelete { get; set; }
        public bool OnBookFileDelete { get; set; }
        public bool OnBookFileDeleteForUpgrade { get; set; }
        public bool OnHealthIssue { get; set; }
        public bool OnDownloadFailure { get; set; }
        public bool OnImportFailure { get; set; }

        // Always false, ignored on input; removed in API v2 (#54)
        public bool OnBookRetag { get; set; }
        public bool OnApplicationUpdate { get; set; }
        public bool SupportsOnGrab { get; set; }
        public bool SupportsOnReleaseImport { get; set; }
        public bool SupportsOnUpgrade { get; set; }
        public bool SupportsOnRename { get; set; }
        public bool SupportsOnAuthorAdded { get; set; }
        public bool SupportsOnAuthorDelete { get; set; }
        public bool SupportsOnBookDelete { get; set; }
        public bool SupportsOnBookFileDelete { get; set; }
        public bool SupportsOnBookFileDeleteForUpgrade { get; set; }
        public bool SupportsOnHealthIssue { get; set; }
        public bool IncludeHealthWarnings { get; set; }
        public bool SupportsOnDownloadFailure { get; set; }
        public bool SupportsOnImportFailure { get; set; }
        public bool SupportsOnBookRetag { get; set; }
        public bool SupportsOnApplicationUpdate { get; set; }
        public string TestCommand { get; set; }
    }

    public class NotificationResourceMapper : ProviderResourceMapper<NotificationResource, NotificationDefinition>
    {
        public override NotificationResource ToResource(NotificationDefinition definition)
        {
            if (definition == null)
            {
                return default(NotificationResource);
            }

            var resource = base.ToResource(definition);

            resource.OnGrab = definition.OnGrab;
            resource.OnReleaseImport = definition.OnReleaseImport;
            resource.OnUpgrade = definition.OnUpgrade;
            resource.OnRename = definition.OnRename;
            resource.OnAuthorAdded = definition.OnResearcherAdded;
            resource.OnAuthorDelete = definition.OnResearcherDelete;
            resource.OnBookDelete = definition.OnWorkDelete;
            resource.OnBookFileDelete = definition.OnWorkFileDelete;
            resource.OnBookFileDeleteForUpgrade = definition.OnWorkFileDeleteForUpgrade;
            resource.OnHealthIssue = definition.OnHealthIssue;
            resource.OnDownloadFailure = definition.OnDownloadFailure;
            resource.OnImportFailure = definition.OnImportFailure;
            resource.OnApplicationUpdate = definition.OnApplicationUpdate;
            resource.SupportsOnGrab = definition.SupportsOnGrab;
            resource.SupportsOnReleaseImport = definition.SupportsOnReleaseImport;
            resource.SupportsOnUpgrade = definition.SupportsOnUpgrade;
            resource.SupportsOnRename = definition.SupportsOnRename;
            resource.SupportsOnAuthorAdded = definition.SupportsOnResearcherAdded;
            resource.SupportsOnAuthorDelete = definition.SupportsOnResearcherDelete;
            resource.SupportsOnBookDelete = definition.SupportsOnWorkDelete;
            resource.SupportsOnBookFileDelete = definition.SupportsOnWorkFileDelete;
            resource.SupportsOnBookFileDeleteForUpgrade = definition.SupportsOnWorkFileDeleteForUpgrade;
            resource.SupportsOnHealthIssue = definition.SupportsOnHealthIssue;
            resource.IncludeHealthWarnings = definition.IncludeHealthWarnings;
            resource.SupportsOnDownloadFailure = definition.SupportsOnDownloadFailure;
            resource.SupportsOnImportFailure = definition.SupportsOnImportFailure;
            resource.SupportsOnApplicationUpdate = definition.SupportsOnApplicationUpdate;

            return resource;
        }

        public override NotificationDefinition ToModel(NotificationResource resource)
        {
            if (resource == null)
            {
                return default(NotificationDefinition);
            }

            var definition = base.ToModel(resource);

            definition.OnGrab = resource.OnGrab;
            definition.OnReleaseImport = resource.OnReleaseImport;
            definition.OnUpgrade = resource.OnUpgrade;
            definition.OnRename = resource.OnRename;
            definition.OnResearcherAdded = resource.OnAuthorAdded;
            definition.OnResearcherDelete = resource.OnAuthorDelete;
            definition.OnWorkDelete = resource.OnBookDelete;
            definition.OnWorkFileDelete = resource.OnBookFileDelete;
            definition.OnWorkFileDeleteForUpgrade = resource.OnBookFileDeleteForUpgrade;
            definition.OnHealthIssue = resource.OnHealthIssue;
            definition.OnDownloadFailure = resource.OnDownloadFailure;
            definition.OnImportFailure = resource.OnImportFailure;
            definition.OnApplicationUpdate = resource.OnApplicationUpdate;
            definition.SupportsOnGrab = resource.SupportsOnGrab;
            definition.SupportsOnReleaseImport = resource.SupportsOnReleaseImport;
            definition.SupportsOnUpgrade = resource.SupportsOnUpgrade;
            definition.SupportsOnRename = resource.SupportsOnRename;
            definition.SupportsOnResearcherAdded = resource.SupportsOnAuthorAdded;
            definition.SupportsOnResearcherDelete = resource.SupportsOnAuthorDelete;
            definition.SupportsOnWorkDelete = resource.SupportsOnBookDelete;
            definition.SupportsOnWorkFileDelete = resource.SupportsOnBookFileDelete;
            definition.SupportsOnWorkFileDeleteForUpgrade = resource.SupportsOnBookFileDeleteForUpgrade;
            definition.SupportsOnHealthIssue = resource.SupportsOnHealthIssue;
            definition.IncludeHealthWarnings = resource.IncludeHealthWarnings;
            definition.SupportsOnDownloadFailure = resource.SupportsOnDownloadFailure;
            definition.SupportsOnImportFailure = resource.SupportsOnImportFailure;
            definition.SupportsOnApplicationUpdate = resource.SupportsOnApplicationUpdate;

            return definition;
        }
    }
}
