using System.Collections.Generic;
using System.Net.Sockets;
using FluentValidation.Results;
using NLog;
using Scholarr.Common.Extensions;
using Scholarr.Core.Books;
using Scholarr.Core.MediaFiles;

namespace Scholarr.Core.Notifications.Subsonic
{
    public class Subsonic : NotificationBase<SubsonicSettings>
    {
        private readonly ISubsonicService _subsonicService;
        private readonly Logger _logger;

        public Subsonic(ISubsonicService subsonicService, Logger logger)
        {
            _subsonicService = subsonicService;
            _logger = logger;
        }

        public override string Link => "http://subsonic.org/";

        public override void OnGrab(GrabMessage grabMessage)
        {
            const string header = "Scholarr - Grabbed";

            Notify(Settings, header, grabMessage.Message);
        }

        public override void OnReleaseImport(WorkDownloadMessage message)
        {
            const string header = "Scholarr - Downloaded";

            Notify(Settings, header, message.Message);
            Update();
        }

        public override void OnRename(Researcher researcher, List<RenamedWorkFile> renamedFiles)
        {
            Update();
        }

        public override void OnResearcherAdded(Researcher researcher)
        {
            Notify(Settings, RESEARCHER_ADDED_TITLE_BRANDED, researcher.Name);
        }

        public override void OnResearcherDelete(ResearcherDeleteMessage deleteMessage)
        {
            const string header = "Scholarr - Researcher Deleted";

            Notify(Settings, header, deleteMessage.Message);

            if (deleteMessage.DeletedFiles)
            {
                Update();
            }
        }

        public override void OnWorkDelete(WorkDeleteMessage deleteMessage)
        {
            const string header = "Scholarr - Work Deleted";

            Notify(Settings, header, deleteMessage.Message);

            if (deleteMessage.DeletedFiles)
            {
                Update();
            }
        }

        public override void OnWorkFileDelete(WorkFileDeleteMessage deleteMessage)
        {
            const string header = "Scholarr - Work File Deleted";

            Notify(Settings, header, deleteMessage.Message);
            Update();
        }

        public override void OnHealthIssue(HealthCheck.HealthCheck healthCheck)
        {
            Notify(Settings, HEALTH_ISSUE_TITLE_BRANDED, healthCheck.Message);
        }

        public override string Name => "Subsonic";

        public override ValidationResult Test()
        {
            var failures = new List<ValidationFailure>();

            failures.AddIfNotNull(_subsonicService.Test(Settings, "Success! Subsonic has been successfully configured!"));

            return new ValidationResult(failures);
        }

        private void Notify(SubsonicSettings settings, string header, string message)
        {
            try
            {
                if (Settings.Notify)
                {
                    _subsonicService.Notify(Settings, $"{header} - {message}");
                }
            }
            catch (SocketException ex)
            {
                var logMessage = $"Unable to connect to Subsonic Host: {Settings.Host}:{Settings.Port}";
                _logger.Debug(ex, logMessage);
            }
        }

        private void Update()
        {
            try
            {
                if (Settings.UpdateLibrary)
                {
                    _subsonicService.Update(Settings);
                }
            }
            catch (SocketException ex)
            {
                var logMessage = $"Unable to connect to Subsonic Host: {Settings.Host}:{Settings.Port}";
                _logger.Debug(ex, logMessage);
            }
        }
    }
}
