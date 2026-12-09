using System;
using System.Collections.Generic;
using System.Linq;
using FluentValidation.Results;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Processes;
using NzbDrone.Common.Serializer;
using NzbDrone.Core.Books;
using NzbDrone.Core.HealthCheck;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.ThingiProvider;
using NzbDrone.Core.Validation;

namespace NzbDrone.Core.Notifications.CustomScript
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
            var author = message.Author;
            var remoteBook = message.RemoteBook;
            var releaseGroup = remoteBook.ParsedBookInfo.ReleaseGroup;
            var environmentVariables = new Dictionary<string, string>();

            environmentVariables.Add("Scholarr_EventType", "Grab");
            environmentVariables.Add("Scholarr_Researcher_Id", author.Id.ToString());
            environmentVariables.Add("Scholarr_Researcher_Name", author.Metadata.Value.Name);
            environmentVariables.Add("Scholarr_Researcher_OpenAlexId", author.Metadata.Value.ForeignAuthorId);
            environmentVariables.Add("Scholarr_Release_WorkCount", remoteBook.Books.Count.ToString());
            environmentVariables.Add("Scholarr_Release_WorkReleaseDates", string.Join(",", remoteBook.Books.Select(e => e.ReleaseDate)));
            environmentVariables.Add("Scholarr_Release_WorkTitles", string.Join("|", remoteBook.Books.Select(e => e.Title)));
            environmentVariables.Add("Scholarr_Release_WorkIds", string.Join("|", remoteBook.Books.Select(e => e.Id.ToString())));
            environmentVariables.Add("Scholarr_Release_OpenAlexIds", remoteBook.Books.Select(x => x.ForeignBookId).ConcatToString("|"));
            environmentVariables.Add("Scholarr_Release_Title", remoteBook.Release.Title);
            environmentVariables.Add("Scholarr_Release_Indexer", remoteBook.Release.Indexer ?? string.Empty);
            environmentVariables.Add("Scholarr_Release_Size", remoteBook.Release.Size.ToString());
            environmentVariables.Add("Scholarr_Release_Quality", remoteBook.ParsedBookInfo.Quality.Quality.Name);
            environmentVariables.Add("Scholarr_Release_QualityVersion", remoteBook.ParsedBookInfo.Quality.Revision.Version.ToString());
            environmentVariables.Add("Scholarr_Release_ReleaseGroup", releaseGroup ?? string.Empty);
            environmentVariables.Add("Scholarr_Release_IndexerFlags", remoteBook.Release.IndexerFlags.ToString());
            environmentVariables.Add("Scholarr_Download_Client", message.DownloadClientName ?? string.Empty);
            environmentVariables.Add("Scholarr_Download_Client_Type", message.DownloadClientType ?? string.Empty);
            environmentVariables.Add("Scholarr_Download_Id", message.DownloadId ?? string.Empty);

            ExecuteScript(environmentVariables);
        }

        public override void OnReleaseImport(BookDownloadMessage message)
        {
            var author = message.Author;
            var book = message.Book;
            var environmentVariables = new Dictionary<string, string>();

            environmentVariables.Add("Scholarr_EventType", "Download");
            environmentVariables.Add("Scholarr_Researcher_Id", author.Id.ToString());
            environmentVariables.Add("Scholarr_Researcher_Name", author.Metadata.Value.Name);
            environmentVariables.Add("Scholarr_Researcher_Path", author.Path);
            environmentVariables.Add("Scholarr_Researcher_OpenAlexId", author.Metadata.Value.ForeignAuthorId);
            environmentVariables.Add("Scholarr_Work_Id", book.Id.ToString());
            environmentVariables.Add("Scholarr_Work_Title", book.Title);
            environmentVariables.Add("Scholarr_Work_OpenAlexId", book.ForeignBookId);
            environmentVariables.Add("Scholarr_Work_ReleaseDate", book.ReleaseDate.ToString());
            environmentVariables.Add("Scholarr_Download_Client", message.DownloadClientInfo?.Name ?? string.Empty);
            environmentVariables.Add("Scholarr_Download_Client_Type", message.DownloadClientInfo?.Type ?? string.Empty);
            environmentVariables.Add("Scholarr_Download_Id", message.DownloadId ?? string.Empty);

            if (message.BookFiles.Any())
            {
                environmentVariables.Add("Scholarr_AddedWorkPaths", string.Join("|", message.BookFiles.Select(e => e.Path)));
            }

            if (message.OldFiles.Any())
            {
                environmentVariables.Add("Scholarr_DeletedPaths", string.Join("|", message.OldFiles.Select(e => e.Path)));
                environmentVariables.Add("Scholarr_DeletedDateAdded", string.Join("|", message.OldFiles.Select(e => e.DateAdded)));
            }

            ExecuteScript(environmentVariables);
        }

        public override void OnRename(Author author, List<RenamedBookFile> renamedFiles)
        {
            var environmentVariables = new Dictionary<string, string>();

            environmentVariables.Add("Scholarr_EventType", "Rename");
            environmentVariables.Add("Scholarr_Researcher_Id", author.Id.ToString());
            environmentVariables.Add("Scholarr_Researcher_Name", author.Metadata.Value.Name);
            environmentVariables.Add("Scholarr_Researcher_Path", author.Path);
            environmentVariables.Add("Scholarr_Researcher_OpenAlexId", author.Metadata.Value.ForeignAuthorId);

            ExecuteScript(environmentVariables);
        }

        public override void OnAuthorAdded(Author author)
        {
            var environmentVariables = new Dictionary<string, string>();

            environmentVariables.Add("Scholarr_EventType", "ResearcherAdded");
            environmentVariables.Add("Scholarr_Researcher_Id", author.Id.ToString());
            environmentVariables.Add("Scholarr_Researcher_Name", author.Metadata.Value.Name);
            environmentVariables.Add("Scholarr_Researcher_Path", author.Path);
            environmentVariables.Add("Scholarr_Researcher_OpenAlexId", author.Metadata.Value.ForeignAuthorId);

            ExecuteScript(environmentVariables);
        }

        public override void OnAuthorDelete(AuthorDeleteMessage deleteMessage)
        {
            var author = deleteMessage.Author;
            var environmentVariables = new Dictionary<string, string>();

            environmentVariables.Add("Scholarr_EventType", "ResearcherDelete");
            environmentVariables.Add("Scholarr_Researcher_Id", author.Id.ToString());
            environmentVariables.Add("Scholarr_Researcher_Name", author.Name);
            environmentVariables.Add("Scholarr_Researcher_Path", author.Path);
            environmentVariables.Add("Scholarr_Researcher_OpenAlexId", author.ForeignAuthorId);
            environmentVariables.Add("Scholarr_Researcher_DeletedFiles", deleteMessage.DeletedFiles.ToString());

            ExecuteScript(environmentVariables);
        }

        public override void OnBookDelete(BookDeleteMessage deleteMessage)
        {
            var author = deleteMessage.Book.Author.Value;
            var book = deleteMessage.Book;

            var environmentVariables = new Dictionary<string, string>();

            environmentVariables.Add("Scholarr_EventType", "WorkDelete");
            environmentVariables.Add("Scholarr_Researcher_Id", author.Id.ToString());
            environmentVariables.Add("Scholarr_Researcher_Name", author.Name);
            environmentVariables.Add("Scholarr_Researcher_Path", author.Path);
            environmentVariables.Add("Scholarr_Researcher_OpenAlexId", author.ForeignAuthorId);
            environmentVariables.Add("Scholarr_Work_Id", book.Id.ToString());
            environmentVariables.Add("Scholarr_Work_Title", book.Title);
            environmentVariables.Add("Scholarr_Work_OpenAlexId", book.ForeignBookId);
            environmentVariables.Add("Scholarr_Work_DeletedFiles", deleteMessage.DeletedFiles.ToString());

            ExecuteScript(environmentVariables);
        }

        public override void OnBookFileDelete(BookFileDeleteMessage deleteMessage)
        {
            var author = deleteMessage.Book.Author.Value;
            var book = deleteMessage.Book;
            var bookFile = deleteMessage.BookFile;
            var edition = bookFile.Edition.Value;

            var environmentVariables = new Dictionary<string, string>();

            environmentVariables.Add("Scholarr_EventType", "WorkFileDelete");
            environmentVariables.Add("Scholarr_Delete_Reason", deleteMessage.Reason.ToString());
            environmentVariables.Add("Scholarr_Researcher_Id", author.Id.ToString());
            environmentVariables.Add("Scholarr_Researcher_Name", author.Name);
            environmentVariables.Add("Scholarr_Researcher_OpenAlexId", author.ForeignAuthorId);
            environmentVariables.Add("Scholarr_Work_Id", book.Id.ToString());
            environmentVariables.Add("Scholarr_Work_Title", book.Title);
            environmentVariables.Add("Scholarr_Work_OpenAlexId", book.ForeignBookId);
            environmentVariables.Add("Scholarr_WorkFile_Id", bookFile.Id.ToString());
            environmentVariables.Add("Scholarr_WorkFile_Path", bookFile.Path);
            environmentVariables.Add("Scholarr_WorkFile_Quality", bookFile.Quality.Quality.Name);
            environmentVariables.Add("Scholarr_WorkFile_QualityVersion", bookFile.Quality.Revision.Version.ToString());
            environmentVariables.Add("Scholarr_WorkFile_ReleaseGroup", bookFile.ReleaseGroup ?? string.Empty);
            environmentVariables.Add("Scholarr_WorkFile_SceneName", bookFile.SceneName ?? string.Empty);
            environmentVariables.Add("Scholarr_WorkFile_Version_Id", edition.Id.ToString());
            environmentVariables.Add("Scholarr_WorkFile_Version_Name", edition.Title);
            environmentVariables.Add("Scholarr_WorkFile_Version_OpenAlexId", edition.ForeignEditionId);

            ExecuteScript(environmentVariables);
        }

        public override void OnBookRetag(BookRetagMessage message)
        {
            var author = message.Author;
            var book = message.Book;
            var bookFile = message.BookFile;
            var environmentVariables = new Dictionary<string, string>();

            environmentVariables.Add("Scholarr_EventType", "WorkRetag");
            environmentVariables.Add("Scholarr_Researcher_Id", author.Id.ToString());
            environmentVariables.Add("Scholarr_Researcher_Name", author.Metadata.Value.Name);
            environmentVariables.Add("Scholarr_Researcher_Path", author.Path);
            environmentVariables.Add("Scholarr_Researcher_OpenAlexId", author.Metadata.Value.ForeignAuthorId);
            environmentVariables.Add("Scholarr_Work_Id", book.Id.ToString());
            environmentVariables.Add("Scholarr_Work_Title", book.Title);
            environmentVariables.Add("Scholarr_Work_OpenAlexId", book.ForeignBookId);
            environmentVariables.Add("Scholarr_Work_ReleaseDate", book.ReleaseDate.ToString());
            environmentVariables.Add("Scholarr_WorkFile_Id", bookFile.Id.ToString());
            environmentVariables.Add("Scholarr_WorkFile_Path", bookFile.Path);
            environmentVariables.Add("Scholarr_WorkFile_Quality", bookFile.Quality.Quality.Name);
            environmentVariables.Add("Scholarr_WorkFile_QualityVersion", bookFile.Quality.Revision.Version.ToString());
            environmentVariables.Add("Scholarr_WorkFile_ReleaseGroup", bookFile.ReleaseGroup ?? string.Empty);
            environmentVariables.Add("Scholarr_WorkFile_SceneName", bookFile.SceneName ?? string.Empty);
            environmentVariables.Add("Scholarr_Tags_Diff", message.Diff.ToJson());
            environmentVariables.Add("Scholarr_Tags_Scrubbed", message.Scrubbed.ToString());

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
                failures.Add(new NzbDroneValidationFailure("Path", "File does not exist"));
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
                        failures.Add(new NzbDroneValidationFailure(string.Empty, $"Script exited with code: {processOutput.ExitCode}"));
                    }
                }
                catch (Exception ex)
                {
                    _logger.Error(ex);
                    failures.Add(new NzbDroneValidationFailure(string.Empty, ex.Message));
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
