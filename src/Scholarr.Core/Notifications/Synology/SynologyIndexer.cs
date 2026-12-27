using System.Collections.Generic;
using FluentValidation.Results;
using Scholarr.Common.EnvironmentInfo;
using Scholarr.Common.Extensions;
using Scholarr.Core.Books;
using Scholarr.Core.MediaFiles;

namespace Scholarr.Core.Notifications.Synology
{
    public class SynologyIndexer : NotificationBase<SynologyIndexerSettings>
    {
        private readonly ISynologyIndexerProxy _indexerProxy;

        public SynologyIndexer(ISynologyIndexerProxy indexerProxy)
        {
            _indexerProxy = indexerProxy;
        }

        public override string Link => "https://www.synology.com";
        public override string Name => "Synology Indexer";

        public override void OnReleaseImport(WorkDownloadMessage message)
        {
            if (Settings.UpdateLibrary)
            {
                foreach (var oldFile in message.OldFiles)
                {
                    var fullPath = oldFile.Path;

                    _indexerProxy.DeleteFile(fullPath);
                }

                foreach (var newFile in message.WorkFiles)
                {
                    var fullPath = newFile.Path;

                    _indexerProxy.AddFile(fullPath);
                }
            }
        }

        public override void OnRename(Researcher researcher, List<RenamedWorkFile> renamedFiles)
        {
            if (Settings.UpdateLibrary)
            {
                _indexerProxy.UpdateFolder(researcher.Path);
            }
        }

        public override void OnResearcherDelete(ResearcherDeleteMessage deleteMessage)
        {
            if (Settings.UpdateLibrary)
            {
                _indexerProxy.DeleteFolder(deleteMessage.Researcher.Path);
            }
        }

        public override void OnWorkDelete(WorkDeleteMessage deleteMessage)
        {
            if (Settings.UpdateLibrary && deleteMessage.DeletedFiles)
            {
                foreach (var workFile in deleteMessage.Work.WorkFiles.Value)
                {
                    _indexerProxy.DeleteFile(workFile.Path);
                }
            }
        }

        public override void OnWorkFileDelete(WorkFileDeleteMessage deleteMessage)
        {
            if (Settings.UpdateLibrary)
            {
                _indexerProxy.DeleteFile(deleteMessage.WorkFile.Path);
            }
        }

        public override ValidationResult Test()
        {
            var failures = new List<ValidationFailure>();

            failures.AddIfNotNull(TestConnection());

            return new ValidationResult(failures);
        }

        protected virtual ValidationFailure TestConnection()
        {
            if (!OsInfo.IsLinux)
            {
                return new ValidationFailure(null, "Must be a Synology");
            }

            if (!_indexerProxy.Test())
            {
                return new ValidationFailure(null, "Not a Synology or synoindex not available");
            }

            return null;
        }
    }
}
