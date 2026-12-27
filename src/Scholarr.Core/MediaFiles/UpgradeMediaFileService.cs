using System.Linq;
using NLog;
using Scholarr.Common.Disk;
using Scholarr.Common.Extensions;
using Scholarr.Core.MediaFiles.WorkImport;
using Scholarr.Core.Parser.Model;

namespace Scholarr.Core.MediaFiles
{
    public interface IUpgradeMediaFiles
    {
        WorkFileMoveResult UpgradeWorkFile(WorkFile workFile, LocalWork localWork, bool copyOnly = false);
    }

    public class UpgradeMediaFileService : IUpgradeMediaFiles
    {
        private readonly IRecycleBinProvider _recycleBinProvider;
        private readonly IMediaFileService _mediaFileService;
        private readonly IMoveWorkFiles _workFileMover;
        private readonly IDiskProvider _diskProvider;
        private readonly Logger _logger;

        public UpgradeMediaFileService(IRecycleBinProvider recycleBinProvider,
                                       IMediaFileService mediaFileService,
                                       IMoveWorkFiles workFileMover,
                                       IDiskProvider diskProvider,
                                       Logger logger)
        {
            _recycleBinProvider = recycleBinProvider;
            _mediaFileService = mediaFileService;
            _workFileMover = workFileMover;
            _diskProvider = diskProvider;
            _logger = logger;
        }

        public WorkFileMoveResult UpgradeWorkFile(WorkFile workFile, LocalWork localWork, bool copyOnly = false)
        {
            var moveFileResult = new WorkFileMoveResult();
            var existingFiles = localWork.Work.BookFiles.Value;

            var rootFolderPath = _diskProvider.GetParentFolder(localWork.Researcher.Path);

            // If there are existing work files and the root folder is missing, throw, so the old file isn't left behind during the import process.
            if (existingFiles.Any() && !_diskProvider.FolderExists(rootFolderPath))
            {
                throw new RootFolderNotFoundException($"Root folder '{rootFolderPath}' was not found.");
            }

            foreach (var file in existingFiles)
            {
                var workFilePath = file.Path;
                var subfolder = rootFolderPath.GetRelativePath(_diskProvider.GetParentFolder(workFilePath));

                if (_diskProvider.FileExists(workFilePath))
                {
                    _logger.Debug("Removing existing book file: {0}", file);
                    _recycleBinProvider.DeleteFile(workFilePath, subfolder);
                }

                moveFileResult.OldFiles.Add(file);
                _mediaFileService.Delete(file, DeleteMediaFileReason.Upgrade);
            }

            if (copyOnly)
            {
                moveFileResult.WorkFile = _workFileMover.CopyWorkFile(workFile, localWork);
            }
            else
            {
                moveFileResult.WorkFile = _workFileMover.MoveWorkFile(workFile, localWork);
            }

            return moveFileResult;
        }
    }
}
