using System.Collections.Generic;
using FluentValidation.Results;
using Scholarr.Common.Extensions;
using Scholarr.Core.Books;

namespace Scholarr.Core.Notifications.Simplepush
{
    public class Simplepush : NotificationBase<SimplepushSettings>
    {
        private readonly ISimplepushProxy _proxy;

        public Simplepush(ISimplepushProxy proxy)
        {
            _proxy = proxy;
        }

        public override string Name => "Simplepush";
        public override string Link => "https://simplepush.io/";

        public override void OnGrab(GrabMessage grabMessage)
        {
            _proxy.SendNotification(WORK_GRABBED_TITLE, grabMessage.Message, Settings);
        }

        public override void OnReleaseImport(WorkDownloadMessage message)
        {
            _proxy.SendNotification(WORK_DOWNLOADED_TITLE, message.Message, Settings);
        }

        public override void OnResearcherAdded(Researcher researcher)
        {
            _proxy.SendNotification(RESEARCHER_ADDED_TITLE, researcher.Name, Settings);
        }

        public override void OnResearcherDelete(ResearcherDeleteMessage deleteMessage)
        {
            _proxy.SendNotification(RESEARCHER_DELETED_TITLE, deleteMessage.Message, Settings);
        }

        public override void OnWorkDelete(WorkDeleteMessage deleteMessage)
        {
            _proxy.SendNotification(WORK_DELETED_TITLE, deleteMessage.Message, Settings);
        }

        public override void OnWorkFileDelete(WorkFileDeleteMessage deleteMessage)
        {
            _proxy.SendNotification(WORK_FILE_DELETED_TITLE, deleteMessage.Message, Settings);
        }

        public override void OnHealthIssue(HealthCheck.HealthCheck healthCheck)
        {
            _proxy.SendNotification(HEALTH_ISSUE_TITLE, healthCheck.Message, Settings);
        }

        public override void OnDownloadFailure(DownloadFailedMessage message)
        {
            _proxy.SendNotification(DOWNLOAD_FAILURE_TITLE, message.Message, Settings);
        }

        public override void OnImportFailure(WorkDownloadMessage message)
        {
            _proxy.SendNotification(IMPORT_FAILURE_TITLE, message.Message, Settings);
        }

        public override void OnApplicationUpdate(ApplicationUpdateMessage updateMessage)
        {
            _proxy.SendNotification(APPLICATION_UPDATE_TITLE, updateMessage.Message, Settings);
        }

        public override ValidationResult Test()
        {
            var failures = new List<ValidationFailure>();

            failures.AddIfNotNull(_proxy.Test(Settings));

            return new ValidationResult(failures);
        }
    }
}
