using System.Collections.Generic;
using Scholarr.Core.Books;
using Scholarr.Core.MediaFiles;
using Scholarr.Core.ThingiProvider;

namespace Scholarr.Core.Notifications
{
    public interface INotification : IProvider
    {
        string Link { get; }

        void OnGrab(GrabMessage grabMessage);
        void OnReleaseImport(WorkDownloadMessage message);
        void OnRename(Researcher researcher, List<RenamedWorkFile> renamedFiles);
        void OnResearcherAdded(Researcher researcher);
        void OnResearcherDelete(ResearcherDeleteMessage deleteMessage);
        void OnWorkDelete(WorkDeleteMessage deleteMessage);
        void OnWorkFileDelete(WorkFileDeleteMessage deleteMessage);
        void OnHealthIssue(HealthCheck.HealthCheck healthCheck);
        void OnApplicationUpdate(ApplicationUpdateMessage updateMessage);
        void OnDownloadFailure(DownloadFailedMessage message);
        void OnImportFailure(WorkDownloadMessage message);
        void ProcessQueue();
        bool SupportsOnGrab { get; }
        bool SupportsOnReleaseImport { get; }
        bool SupportsOnUpgrade { get; }
        bool SupportsOnRename { get; }
        bool SupportsOnResearcherAdded { get; }
        bool SupportsOnResearcherDelete { get; }
        bool SupportsOnWorkDelete { get; }
        bool SupportsOnWorkFileDelete { get; }
        bool SupportsOnWorkFileDeleteForUpgrade { get; }
        bool SupportsOnHealthIssue { get; }
        bool SupportsOnApplicationUpdate { get; }
        bool SupportsOnDownloadFailure { get; }
        bool SupportsOnImportFailure { get; }
    }
}
