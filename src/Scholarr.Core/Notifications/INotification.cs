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
        void OnRename(Author author, List<RenamedWorkFile> renamedFiles);
        void OnAuthorAdded(Author author);
        void OnAuthorDelete(AuthorDeleteMessage deleteMessage);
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
        bool SupportsOnAuthorAdded { get; }
        bool SupportsOnAuthorDelete { get; }
        bool SupportsOnWorkDelete { get; }
        bool SupportsOnWorkFileDelete { get; }
        bool SupportsOnWorkFileDeleteForUpgrade { get; }
        bool SupportsOnHealthIssue { get; }
        bool SupportsOnApplicationUpdate { get; }
        bool SupportsOnDownloadFailure { get; }
        bool SupportsOnImportFailure { get; }
    }
}
