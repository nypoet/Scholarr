using System.Collections.Generic;
using FluentValidation.Results;
using Scholarr.Common.Extensions;
using Scholarr.Core.Books;

namespace Scholarr.Core.Notifications.Join
{
    public class Join : NotificationBase<JoinSettings>
    {
        private readonly IJoinProxy _proxy;

        public Join(IJoinProxy proxy)
        {
            _proxy = proxy;
        }

        public override string Name => "Join";

        public override string Link => "https://joaoapps.com/join/";

        public override void OnGrab(GrabMessage message)
        {
            _proxy.SendNotification(WORK_GRABBED_TITLE_BRANDED, message.Message, Settings);
        }

        public override void OnReleaseImport(WorkDownloadMessage message)
        {
            _proxy.SendNotification(WORK_DOWNLOADED_TITLE_BRANDED, message.Message, Settings);
        }

        public override void OnResearcherAdded(Researcher researcher)
        {
            _proxy.SendNotification(RESEARCHER_ADDED_TITLE_BRANDED, researcher.Name, Settings);
        }

        public override void OnResearcherDelete(ResearcherDeleteMessage deleteMessage)
        {
            _proxy.SendNotification(RESEARCHER_DELETED_TITlE_BRANDED, deleteMessage.Message, Settings);
        }

        public override void OnWorkDelete(WorkDeleteMessage deleteMessage)
        {
            _proxy.SendNotification(WORK_DELETED_TITLE_BRANDED, deleteMessage.Message, Settings);
        }

        public override void OnWorkFileDelete(WorkFileDeleteMessage deleteMessage)
        {
            _proxy.SendNotification(WORK_FILE_DELETED_TITLE_BRANDED, deleteMessage.Message, Settings);
        }

        public override void OnHealthIssue(HealthCheck.HealthCheck message)
        {
            _proxy.SendNotification(HEALTH_ISSUE_TITLE_BRANDED, message.Message, Settings);
        }

        public override void OnApplicationUpdate(ApplicationUpdateMessage updateMessage)
        {
            _proxy.SendNotification(APPLICATION_UPDATE_TITLE_BRANDED, updateMessage.Message, Settings);
        }

        public override ValidationResult Test()
        {
            var failures = new List<ValidationFailure>();

            failures.AddIfNotNull(_proxy.Test(Settings));

            return new ValidationResult(failures);
        }
    }
}
