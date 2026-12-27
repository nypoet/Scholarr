using System;
using System.Collections.Generic;
using System.Linq;
using FluentValidation.Results;
using NLog;
using Scholarr.Common.Disk;
using Scholarr.Common.Extensions;
using Scholarr.Common.Processes;
using Scholarr.Core.Books;
using Scholarr.Core.HealthCheck;
using Scholarr.Core.MediaFiles;
using Scholarr.Core.ThingiProvider;
using Scholarr.Core.Validation;

namespace Scholarr.Core.Notifications.CustomScript
{
    public class CustomScript : NotificationBase<CustomScriptSettings>
    {
        private readonly IDiskProvider _diskProvider;
        private readonly IProcessProvider _processProvider;
        private readonly Logger _logger;

        public CustomScript(IDiskProvider diskProvider, IProcessProvider processProvider, Logger logger)
        {
            _diskProvider = diskProvider;
            _processProvider = processProvider;
            _logger = logger;
        }

        public override string Name => "Custom Script";

        public override string Link => null;

        public override ProviderMessage Message => new ProviderMessage("Testing will execute the script with the EventType set to Test, ensure your script handles this correctly", ProviderMessageType.Warning);

        public override void OnGrab(GrabMessage message)
        {
            var researcher = message.Researcher;
            var remoteWork = message.RemoteWork;
            var releaseGroup = remoteWork.ParsedWorkInfo.ReleaseGroup;
            var environmentVariables = new Dictionary<string, string>();

            environmentVariables.Add("Scholarr_EventType", "Grab");
            environmentVariables.Add("Scholarr_Researcher_Id", researcher.Id.ToString());
            environmentVariables.Add("Scholarr_Researcher_Name", researcher.Metadata.Value.Name);
            environmentVariables.Add("Scholarr_Researcher_OpenAlexId", researcher.Metadata.Value.ForeignResearcherId);
            environmentVariables.Add("Scholarr_Release_WorkCount", remoteWork.Works.Count.ToString());
            environmentVariables.Add("Scholarr_Release_WorkReleaseDates", string.Join(",", remoteWork.Works.Select(e => e.ReleaseDate)));
            environmentVariables.Add("Scholarr_Release_WorkTitles", string.Join("|", remoteWork.Works.Select(e => e.Title)));
            environmentVariables.Add("Scholarr_Release_WorkIds", string.Join("|", remoteWork.Works.Select(e => e.Id.ToString())));
            environmentVariables.Add("Scholarr_Release_OpenAlexIds", remoteWork.Works.Select(x => x.ForeignWorkId).ConcatToString("|"));
            environmentVariables.Add("Scholarr_Release_Title", remoteWork.Release.Title);
            environmentVariables.Add("Scholarr_Release_Indexer", remoteWork.Release.Indexer ?? string.Empty);
            environmentVariables.Add("Scholarr_Release_Size", remoteWork.Release.Size.ToString());
            environmentVariables.Add("Scholarr_Release_Quality", remoteWork.ParsedWorkInfo.Quality.Quality.Name);
            environmentVariables.Add("Scholarr_Release_QualityVersion", remoteWork.ParsedWorkInfo.Quality.Revision.Version.ToString());
            environmentVariables.Add("Scholarr_Release_ReleaseGroup", releaseGroup ?? string.Empty);
            environmentVariables.Add("Scholarr_Release_IndexerFlags", remoteWork.Release.IndexerFlags.ToString());
            environmentVariables.Add("Scholarr_Download_Client", message.DownloadClientName ?? string.Empty);
            environmentVariables.Add("Scholarr_Download_Client_Type", message.DownloadClientType ?? string.Empty);
            environmentVariables.Add("Scholarr_Download_Id", message.DownloadId ?? string.Empty);

            ExecuteScript(environmentVariables);
        }

        public override void OnReleaseImport(WorkDownloadMessage message)
        {
            var researcher = message.Researcher;
            var work = message.Work;
            var environmentVariables = new Dictionary<string, string>();

            environmentVariables.Add("Scholarr_EventType", "Download");
            environmentVariables.Add("Scholarr_Researcher_Id", researcher.Id.ToString());
            environmentVariables.Add("Scholarr_Researcher_Name", researcher.Metadata.Value.Name);
            environmentVariables.Add("Scholarr_Researcher_Path", researcher.Path);
            environmentVariables.Add("Scholarr_Researcher_OpenAlexId", researcher.Metadata.Value.ForeignResearcherId);
            environmentVariables.Add("Scholarr_Work_Id", work.Id.ToString());
            environmentVariables.Add("Scholarr_Work_Title", work.Title);
            environmentVariables.Add("Scholarr_Work_OpenAlexId", work.ForeignWorkId);
            environmentVariables.Add("Scholarr_Work_ReleaseDate", work.ReleaseDate.ToString());
            environmentVariables.Add("Scholarr_Download_Client", message.DownloadClientInfo?.Name ?? string.Empty);
            environmentVariables.Add("Scholarr_Download_Client_Type", message.DownloadClientInfo?.Type ?? string.Empty);
            environmentVariables.Add("Scholarr_Download_Id", message.DownloadId ?? string.Empty);

            if (message.WorkFiles.Any())
            {
                environmentVariables.Add("Scholarr_AddedWorkPaths", string.Join("|", message.WorkFiles.Select(e => e.Path)));
            }

            if (message.OldFiles.Any())
            {
                environmentVariables.Add("Scholarr_DeletedPaths", string.Join("|", message.OldFiles.Select(e => e.Path)));
                environmentVariables.Add("Scholarr_DeletedDateAdded", string.Join("|", message.OldFiles.Select(e => e.DateAdded)));
            }

            ExecuteScript(environmentVariables);
        }

        public override void OnRename(Researcher researcher, List<RenamedWorkFile> renamedFiles)
        {
            var environmentVariables = new Dictionary<string, string>();

            environmentVariables.Add("Scholarr_EventType", "Rename");
            environmentVariables.Add("Scholarr_Researcher_Id", researcher.Id.ToString());
            environmentVariables.Add("Scholarr_Researcher_Name", researcher.Metadata.Value.Name);
            environmentVariables.Add("Scholarr_Researcher_Path", researcher.Path);
            environmentVariables.Add("Scholarr_Researcher_OpenAlexId", researcher.Metadata.Value.ForeignResearcherId);

            ExecuteScript(environmentVariables);
        }

        public override void OnResearcherAdded(Researcher researcher)
        {
            var environmentVariables = new Dictionary<string, string>();

            environmentVariables.Add("Scholarr_EventType", "ResearcherAdded");
            environmentVariables.Add("Scholarr_Researcher_Id", researcher.Id.ToString());
            environmentVariables.Add("Scholarr_Researcher_Name", researcher.Metadata.Value.Name);
            environmentVariables.Add("Scholarr_Researcher_Path", researcher.Path);
            environmentVariables.Add("Scholarr_Researcher_OpenAlexId", researcher.Metadata.Value.ForeignResearcherId);

            ExecuteScript(environmentVariables);
        }

        public override void OnResearcherDelete(ResearcherDeleteMessage deleteMessage)
        {
            var researcher = deleteMessage.Researcher;
            var environmentVariables = new Dictionary<string, string>();

            environmentVariables.Add("Scholarr_EventType", "ResearcherDelete");
            environmentVariables.Add("Scholarr_Researcher_Id", researcher.Id.ToString());
            environmentVariables.Add("Scholarr_Researcher_Name", researcher.Name);
            environmentVariables.Add("Scholarr_Researcher_Path", researcher.Path);
            environmentVariables.Add("Scholarr_Researcher_OpenAlexId", researcher.ForeignResearcherId);
            environmentVariables.Add("Scholarr_Researcher_DeletedFiles", deleteMessage.DeletedFiles.ToString());

            ExecuteScript(environmentVariables);
        }

        public override void OnWorkDelete(WorkDeleteMessage deleteMessage)
        {
            var researcher = deleteMessage.Work.Researcher.Value;
            var work = deleteMessage.Work;

            var environmentVariables = new Dictionary<string, string>();

            environmentVariables.Add("Scholarr_EventType", "WorkDelete");
            environmentVariables.Add("Scholarr_Researcher_Id", researcher.Id.ToString());
            environmentVariables.Add("Scholarr_Researcher_Name", researcher.Name);
            environmentVariables.Add("Scholarr_Researcher_Path", researcher.Path);
            environmentVariables.Add("Scholarr_Researcher_OpenAlexId", researcher.ForeignResearcherId);
            environmentVariables.Add("Scholarr_Work_Id", work.Id.ToString());
            environmentVariables.Add("Scholarr_Work_Title", work.Title);
            environmentVariables.Add("Scholarr_Work_OpenAlexId", work.ForeignWorkId);
            environmentVariables.Add("Scholarr_Work_DeletedFiles", deleteMessage.DeletedFiles.ToString());

            ExecuteScript(environmentVariables);
        }

        public override void OnWorkFileDelete(WorkFileDeleteMessage deleteMessage)
        {
            var researcher = deleteMessage.Work.Researcher.Value;
            var work = deleteMessage.Work;
            var workFile = deleteMessage.WorkFile;
            var workVersion = workFile.WorkVersion.Value;

            var environmentVariables = new Dictionary<string, string>();

            environmentVariables.Add("Scholarr_EventType", "WorkFileDelete");
            environmentVariables.Add("Scholarr_Delete_Reason", deleteMessage.Reason.ToString());
            environmentVariables.Add("Scholarr_Researcher_Id", researcher.Id.ToString());
            environmentVariables.Add("Scholarr_Researcher_Name", researcher.Name);
            environmentVariables.Add("Scholarr_Researcher_OpenAlexId", researcher.ForeignResearcherId);
            environmentVariables.Add("Scholarr_Work_Id", work.Id.ToString());
            environmentVariables.Add("Scholarr_Work_Title", work.Title);
            environmentVariables.Add("Scholarr_Work_OpenAlexId", work.ForeignWorkId);
            environmentVariables.Add("Scholarr_WorkFile_Id", workFile.Id.ToString());
            environmentVariables.Add("Scholarr_WorkFile_Path", workFile.Path);
            environmentVariables.Add("Scholarr_WorkFile_Quality", workFile.Quality.Quality.Name);
            environmentVariables.Add("Scholarr_WorkFile_QualityVersion", workFile.Quality.Revision.Version.ToString());
            environmentVariables.Add("Scholarr_WorkFile_ReleaseGroup", workFile.ReleaseGroup ?? string.Empty);
            environmentVariables.Add("Scholarr_WorkFile_SceneName", workFile.SceneName ?? string.Empty);
            environmentVariables.Add("Scholarr_WorkFile_Version_Id", workVersion.Id.ToString());
            environmentVariables.Add("Scholarr_WorkFile_Version_Name", workVersion.Title);
            environmentVariables.Add("Scholarr_WorkFile_Version_OpenAlexId", workVersion.ForeignVersionId);

            ExecuteScript(environmentVariables);
        }

        public override void OnHealthIssue(HealthCheck.HealthCheck healthCheck)
        {
            var environmentVariables = new Dictionary<string, string>();

            environmentVariables.Add("Scholarr_EventType", "HealthIssue");
            environmentVariables.Add("Scholarr_Health_Issue_Level", Enum.GetName(typeof(HealthCheckResult), healthCheck.Type));
            environmentVariables.Add("Scholarr_Health_Issue_Message", healthCheck.Message);
            environmentVariables.Add("Scholarr_Health_Issue_Type", healthCheck.Source.Name);
            environmentVariables.Add("Scholarr_Health_Issue_Wiki", healthCheck.WikiUrl?.ToString() ?? string.Empty);

            ExecuteScript(environmentVariables);
        }

        public override void OnApplicationUpdate(ApplicationUpdateMessage updateMessage)
        {
            var environmentVariables = new Dictionary<string, string>();

            environmentVariables.Add("Scholarr_EventType", "ApplicationUpdate");
            environmentVariables.Add("Scholarr_Update_Message", updateMessage.Message);
            environmentVariables.Add("Scholarr_Update_NewVersion", updateMessage.NewVersion.ToString());
            environmentVariables.Add("Scholarr_Update_PreviousVersion", updateMessage.PreviousVersion.ToString());

            ExecuteScript(environmentVariables);
        }

        public override ValidationResult Test()
        {
            var failures = new List<ValidationFailure>();

            if (!_diskProvider.FileExists(Settings.Path))
            {
                failures.Add(new ScholarrValidationFailure("Path", "File does not exist"));
            }

            if (failures.Empty())
            {
                try
                {
                    var environmentVariables = new Dictionary<string, string>();
                    environmentVariables.Add("Scholarr_EventType", "Test");

                    var processOutput = ExecuteScript(environmentVariables);

                    if (processOutput.ExitCode != 0)
                    {
                        failures.Add(new ScholarrValidationFailure(string.Empty, $"Script exited with code: {processOutput.ExitCode}"));
                    }
                }
                catch (Exception ex)
                {
                    _logger.Error(ex);
                    failures.Add(new ScholarrValidationFailure(string.Empty, ex.Message));
                }
            }

            return new ValidationResult(failures);
        }

        private ProcessOutput ExecuteScript(Dictionary<string, string> environmentVariables)
        {
            _logger.Debug("Executing external script: {0}", Settings.Path);

            var processOutput = _processProvider.StartAndCapture(Settings.Path, Settings.Arguments, environmentVariables);

            _logger.Debug("Executed external script: {0} - Status: {1}", Settings.Path, processOutput.ExitCode);
            _logger.Debug($"Script Output: {System.Environment.NewLine}{string.Join(System.Environment.NewLine, processOutput.Lines)}");

            return processOutput;
        }
    }
}
