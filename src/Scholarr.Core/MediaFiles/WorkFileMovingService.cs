using System;
using System.IO;
using NLog;
using Scholarr.Common.Disk;
using Scholarr.Common.EnsureThat;
using Scholarr.Core.Books;
using Scholarr.Core.Configuration;
using Scholarr.Core.MediaFiles.Events;
using Scholarr.Core.MediaFiles.WorkImport;
using Scholarr.Core.Messaging.Events;
using Scholarr.Core.Organizer;
using Scholarr.Core.Parser.Model;

namespace Scholarr.Core.MediaFiles
{
    public interface IMoveWorkFiles
    {
        WorkFile MoveWorkFile(WorkFile workFile, Researcher researcher);
        WorkFile MoveWorkFile(WorkFile workFile, LocalWork localWork);
        WorkFile CopyWorkFile(WorkFile workFile, LocalWork localWork);
    }

    public class WorkFileMovingService : IMoveWorkFiles
    {
        private readonly IWorkVersionService _workVersionService;
        private readonly IUpdateWorkFileService _updateWorkFileService;
        private readonly IBuildFileNames _buildFileNames;
        private readonly IDiskTransferService _diskTransferService;
        private readonly IDiskProvider _diskProvider;
        private readonly IRootFolderWatchingService _rootFolderWatchingService;
        private readonly IMediaFileAttributeService _mediaFileAttributeService;
        private readonly IEventAggregator _eventAggregator;
        private readonly IConfigService _configService;
        private readonly Logger _logger;

        public WorkFileMovingService(IWorkVersionService workVersionService,
                                      IUpdateWorkFileService updateWorkFileService,
                                      IBuildFileNames buildFileNames,
                                      IDiskTransferService diskTransferService,
                                      IDiskProvider diskProvider,
                                      IRootFolderWatchingService rootFolderWatchingService,
                                      IMediaFileAttributeService mediaFileAttributeService,
                                      IEventAggregator eventAggregator,
                                      IConfigService configService,
                                      Logger logger)
        {
            _workVersionService = workVersionService;
            _updateWorkFileService = updateWorkFileService;
            _buildFileNames = buildFileNames;
            _diskTransferService = diskTransferService;
            _diskProvider = diskProvider;
            _rootFolderWatchingService = rootFolderWatchingService;
            _mediaFileAttributeService = mediaFileAttributeService;
            _eventAggregator = eventAggregator;
            _configService = configService;
            _logger = logger;
        }

        public WorkFile MoveWorkFile(WorkFile workFile, Researcher researcher)
        {
            var workVersion = _workVersionService.GetWorkVersion(workFile.VersionId);
            var newFileName = _buildFileNames.BuildWorkFileName(researcher, workVersion, workFile);
            var filePath = _buildFileNames.BuildWorkFilePath(researcher, workVersion, newFileName, Path.GetExtension(workFile.Path));

            EnsureWorkFolder(workFile, researcher, workVersion.Work.Value, filePath);

            _logger.Debug("Renaming work file: {0} to {1}", workFile, filePath);

            return TransferFile(workFile, researcher, workFile.WorkVersion.Value.Work.Value, filePath, TransferMode.Move);
        }

        public WorkFile MoveWorkFile(WorkFile workFile, LocalWork localWork)
        {
            var newFileName = _buildFileNames.BuildWorkFileName(localWork.Researcher, localWork.WorkVersion, workFile);
            var filePath = _buildFileNames.BuildWorkFilePath(localWork.Researcher, localWork.WorkVersion, newFileName, Path.GetExtension(localWork.Path));

            EnsureTrackFolder(workFile, localWork, filePath);

            _logger.Debug("Moving work file: {0} to {1}", workFile.Path, filePath);

            return TransferFile(workFile, localWork.Researcher, localWork.Work, filePath, TransferMode.Move);
        }

        public WorkFile CopyWorkFile(WorkFile workFile, LocalWork localWork)
        {
            var newFileName = _buildFileNames.BuildWorkFileName(localWork.Researcher, localWork.WorkVersion, workFile);
            var filePath = _buildFileNames.BuildWorkFilePath(localWork.Researcher, localWork.WorkVersion, newFileName, Path.GetExtension(localWork.Path));

            EnsureTrackFolder(workFile, localWork, filePath);

            if (_configService.CopyUsingHardlinks)
            {
                _logger.Debug("Hardlinking work file: {0} to {1}", workFile.Path, filePath);
                return TransferFile(workFile, localWork.Researcher, localWork.Work, filePath, TransferMode.HardLinkOrCopy);
            }

            _logger.Debug("Copying work file: {0} to {1}", workFile.Path, filePath);
            return TransferFile(workFile, localWork.Researcher, localWork.Work, filePath, TransferMode.Copy);
        }

        private WorkFile TransferFile(WorkFile workFile, Researcher researcher, Work work, string destinationFilePath, TransferMode mode)
        {
            Ensure.That(workFile, () => workFile).IsNotNull();
            Ensure.That(researcher, () => researcher).IsNotNull();
            Ensure.That(destinationFilePath, () => destinationFilePath).IsValidPath(PathValidationType.CurrentOs);

            var workFilePath = workFile.Path;

            if (!_diskProvider.FileExists(workFilePath))
            {
                throw new FileNotFoundException("Work file path does not exist", workFilePath);
            }

            if (workFilePath == destinationFilePath)
            {
                throw new SameFilenameException("File not moved, source and destination are the same", workFilePath);
            }

            _rootFolderWatchingService.ReportFileSystemChangeBeginning(workFilePath, destinationFilePath);
            _diskTransferService.TransferFile(workFilePath, destinationFilePath, mode);

            workFile.Path = destinationFilePath;

            _updateWorkFileService.ChangeFileDateForFile(workFile, researcher, work);

            try
            {
                _mediaFileAttributeService.SetFolderLastWriteTime(researcher.Path, workFile.DateAdded);
            }
            catch (Exception ex)
            {
                _logger.Warn(ex, "Unable to set last write time");
            }

            _mediaFileAttributeService.SetFilePermissions(destinationFilePath);

            return workFile;
        }

        private void EnsureTrackFolder(WorkFile workFile, LocalWork localWork, string filePath)
        {
            EnsureWorkFolder(workFile, localWork.Researcher, localWork.Work, filePath);
        }

        private void EnsureWorkFolder(WorkFile workFile, Researcher researcher, Work work, string filePath)
        {
            var trackFolder = Path.GetDirectoryName(filePath);
            var workFolder = _buildFileNames.BuildWorkPath(researcher);
            var researcherFolder = researcher.Path;
            var rootFolder = new OsPath(researcherFolder).Directory.FullPath;

            if (!_diskProvider.FolderExists(rootFolder))
            {
                throw new RootFolderNotFoundException(string.Format("Root folder '{0}' was not found.", rootFolder));
            }

            var changed = false;
            var newEvent = new TrackFolderCreatedEvent(researcher, workFile);

            _rootFolderWatchingService.ReportFileSystemChangeBeginning(researcherFolder, workFolder, trackFolder);

            if (!_diskProvider.FolderExists(researcherFolder))
            {
                CreateFolder(researcherFolder);
                newEvent.ResearcherFolder = researcherFolder;
                changed = true;
            }

            if (researcherFolder != workFolder && !_diskProvider.FolderExists(workFolder))
            {
                CreateFolder(workFolder);
                newEvent.WorkFolder = workFolder;
                changed = true;
            }

            if (workFolder != trackFolder && !_diskProvider.FolderExists(trackFolder))
            {
                CreateFolder(trackFolder);
                newEvent.TrackFolder = trackFolder;
                changed = true;
            }

            if (changed)
            {
                _eventAggregator.PublishEvent(newEvent);
            }
        }

        private void CreateFolder(string directoryName)
        {
            Ensure.That(directoryName, () => directoryName).IsNotNullOrWhiteSpace();

            var parentFolder = new OsPath(directoryName).Directory.FullPath;
            if (!_diskProvider.FolderExists(parentFolder))
            {
                CreateFolder(parentFolder);
            }

            try
            {
                _diskProvider.CreateFolder(directoryName);
            }
            catch (IOException ex)
            {
                _logger.Error(ex, "Unable to create directory: {0}", directoryName);
            }

            _mediaFileAttributeService.SetFolderPermissions(directoryName);
        }
    }
}
