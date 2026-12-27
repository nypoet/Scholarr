using System;
using System.Net;
using NLog;
using Scholarr.Common.Disk;
using Scholarr.Common.Extensions;
using Scholarr.Core.Books;
using Scholarr.Core.Books.Events;
using Scholarr.Core.Configuration;
using Scholarr.Core.Exceptions;
using Scholarr.Core.MediaFiles.Events;
using Scholarr.Core.Messaging;
using Scholarr.Core.Messaging.Events;

namespace Scholarr.Core.MediaFiles
{
    public interface IDeleteMediaFiles
    {
        void DeleteTrackFile(Researcher researcher, WorkFile workFile);
        void DeleteTrackFile(WorkFile workFile, string subfolder = "");
    }

    public class MediaFileDeletionService : IDeleteMediaFiles,
                                            IHandleAsync<ResearcherDeletedEvent>,
                                            IHandleAsync<WorkDeletedEvent>,
                                            IHandle<WorkFileDeletedEvent>
    {
        private readonly IDiskProvider _diskProvider;
        private readonly IRecycleBinProvider _recycleBinProvider;
        private readonly IMediaFileService _mediaFileService;
        private readonly IResearcherService _researcherService;
        private readonly IConfigService _configService;
        private readonly IEventAggregator _eventAggregator;
        private readonly Logger _logger;

        public MediaFileDeletionService(IDiskProvider diskProvider,
                                        IRecycleBinProvider recycleBinProvider,
                                        IMediaFileService mediaFileService,
                                        IResearcherService researcherService,
                                        IConfigService configService,
                                        IEventAggregator eventAggregator,
                                        Logger logger)
        {
            _diskProvider = diskProvider;
            _recycleBinProvider = recycleBinProvider;
            _mediaFileService = mediaFileService;
            _researcherService = researcherService;
            _configService = configService;
            _eventAggregator = eventAggregator;
            _logger = logger;
        }

        public void DeleteTrackFile(Researcher researcher, WorkFile workFile)
        {
            var fullPath = workFile.Path;
            var rootFolder = _diskProvider.GetParentFolder(researcher.Path);

            if (!_diskProvider.FolderExists(rootFolder))
            {
                _logger.Warn("Author's root folder ({0}) doesn't exist.", rootFolder);
                throw new ScholarrClientException(HttpStatusCode.Conflict, "Author's root folder ({0}) doesn't exist.", rootFolder);
            }

            if (_diskProvider.GetDirectories(rootFolder).Empty())
            {
                _logger.Warn("Author's root folder ({0}) is empty.", rootFolder);
                throw new ScholarrClientException(HttpStatusCode.Conflict, "Author's root folder ({0}) is empty.", rootFolder);
            }

            if (_diskProvider.FolderExists(researcher.Path))
            {
                var subfolder = _diskProvider.GetParentFolder(researcher.Path).GetRelativePath(_diskProvider.GetParentFolder(fullPath));
                DeleteTrackFile(workFile, subfolder);
            }
            else
            {
                // delete from db even if the researcher folder is missing
                _mediaFileService.Delete(workFile, DeleteMediaFileReason.Manual);
            }
        }

        public void DeleteTrackFile(WorkFile workFile, string subfolder = "")
        {
            var fullPath = workFile.Path;

            if (_diskProvider.FileExists(fullPath))
            {
                _logger.Info("Deleting book file: {0}", fullPath);
                DeleteFile(workFile, subfolder);
            }

            // Delete the track file from the database to clean it up even if the file was already deleted
            _mediaFileService.Delete(workFile, DeleteMediaFileReason.Manual);

            _eventAggregator.PublishEvent(new DeleteCompletedEvent());
        }

        private void DeleteFile(WorkFile workFile, string subfolder = "")
        {
            try
            {
                _recycleBinProvider.DeleteFile(workFile.Path, subfolder);
            }
            catch (Exception e)
            {
                _logger.Error(e, "Unable to delete book file");
                throw new ScholarrClientException(HttpStatusCode.InternalServerError, "Unable to delete book file");
            }
        }

        public void HandleAsync(ResearcherDeletedEvent message)
        {
            if (message.DeleteFiles)
            {
                var researcher = message.Researcher;

                var allResearchers = _researcherService.AllResearcherPaths();

                foreach (var s in allResearchers)
                {
                    if (s.Key == researcher.Id)
                    {
                        continue;
                    }

                    if (researcher.Path.IsParentPath(s.Value))
                    {
                        _logger.Error("Author path: '{0}' is a parent of another author, not deleting files.", researcher.Path);
                        return;
                    }

                    if (researcher.Path.PathEquals(s.Value))
                    {
                        _logger.Error("Author path: '{0}' is the same as another author, not deleting files.", researcher.Path);
                        return;
                    }
                }

                if (_diskProvider.FolderExists(message.Researcher.Path))
                {
                    _recycleBinProvider.DeleteFolder(message.Researcher.Path);
                }

                _eventAggregator.PublishEvent(new DeleteCompletedEvent());
            }
        }

        public void HandleAsync(WorkDeletedEvent message)
        {
            if (message.DeleteFiles)
            {
                var files = _mediaFileService.GetFilesByWork(message.Work.Id);
                foreach (var file in files)
                {
                    DeleteFile(file);
                }
            }
        }

        [EventHandleOrder(EventHandleOrder.Last)]
        public void Handle(WorkFileDeletedEvent message)
        {
            if (message.Reason == DeleteMediaFileReason.Upgrade)
            {
                return;
            }

            if (_configService.DeleteEmptyFolders)
            {
                var researcher = message.WorkFile.Researcher.Value;
                var workFolder = message.WorkFile.Path.GetParentPath();

                if (_diskProvider.GetFiles(researcher.Path, true).Empty())
                {
                    _diskProvider.DeleteFolder(researcher.Path, true);
                }
                else if (_diskProvider.GetFiles(workFolder, true).Empty())
                {
                    _diskProvider.RemoveEmptySubfolders(workFolder);
                }
            }
        }
    }
}
