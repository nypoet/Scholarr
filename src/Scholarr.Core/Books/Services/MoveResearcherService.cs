using System.IO;
using NLog;
using Scholarr.Common.Disk;
using Scholarr.Common.Extensions;
using Scholarr.Common.Instrumentation.Extensions;
using Scholarr.Core.Books.Commands;
using Scholarr.Core.Books.Events;
using Scholarr.Core.MediaFiles;
using Scholarr.Core.Messaging.Commands;
using Scholarr.Core.Messaging.Events;
using Scholarr.Core.Organizer;

namespace Scholarr.Core.Books
{
    public class MoveResearcherService : IExecute<MoveResearcherCommand>, IExecute<BulkMoveResearcherCommand>
    {
        private readonly IResearcherService _researcherService;
        private readonly IBuildFileNames _filenameBuilder;
        private readonly IDiskProvider _diskProvider;
        private readonly IRootFolderWatchingService _rootFolderWatchingService;
        private readonly IDiskTransferService _diskTransferService;
        private readonly IEventAggregator _eventAggregator;
        private readonly Logger _logger;

        public MoveResearcherService(IResearcherService researcherService,
                                 IBuildFileNames filenameBuilder,
                                 IDiskProvider diskProvider,
                                 IRootFolderWatchingService rootFolderWatchingService,
                                 IDiskTransferService diskTransferService,
                                 IEventAggregator eventAggregator,
                                 Logger logger)
        {
            _researcherService = researcherService;
            _filenameBuilder = filenameBuilder;
            _diskProvider = diskProvider;
            _rootFolderWatchingService = rootFolderWatchingService;
            _diskTransferService = diskTransferService;
            _eventAggregator = eventAggregator;
            _logger = logger;
        }

        private void MoveSingleResearcher(Researcher researcher, string sourcePath, string destinationPath, int? index = null, int? total = null)
        {
            if (!_diskProvider.FolderExists(sourcePath))
            {
                _logger.Debug("Folder '{0}' for '{1}' does not exist, not moving.", sourcePath, researcher.Name);
                return;
            }

            if (index != null && total != null)
            {
                _logger.ProgressInfo("Moving {0} from '{1}' to '{2}' ({3}/{4})", researcher.Name, sourcePath, destinationPath, index + 1, total);
            }
            else
            {
                _logger.ProgressInfo("Moving {0} from '{1}' to '{2}'", researcher.Name, sourcePath, destinationPath);
            }

            if (sourcePath.PathEquals(destinationPath))
            {
                _logger.ProgressInfo("{0} is already in the specified location '{1}'.", researcher.Name, destinationPath);
                return;
            }

            try
            {
                _rootFolderWatchingService.ReportFileSystemChangeBeginning(sourcePath, destinationPath);

                _diskTransferService.TransferFolder(sourcePath, destinationPath, TransferMode.Move);

                _logger.ProgressInfo("{0} moved successfully to {1}", researcher.Name, destinationPath);

                _eventAggregator.PublishEvent(new ResearcherMovedEvent(researcher, sourcePath, destinationPath));
            }
            catch (IOException ex)
            {
                _logger.Error(ex, "Unable to move researcher from '{0}' to '{1}'. Try moving files manually", sourcePath, destinationPath);

                RevertPath(researcher.Id, sourcePath);
            }
        }

        private void RevertPath(int researcherId, string path)
        {
            var researcher = _researcherService.GetResearcher(researcherId);

            researcher.Path = path;
            _researcherService.UpdateResearcher(researcher);
        }

        public void Execute(MoveResearcherCommand message)
        {
            var researcher = _researcherService.GetResearcher(message.ResearcherId);
            MoveSingleResearcher(researcher, message.SourcePath, message.DestinationPath);
        }

        public void Execute(BulkMoveResearcherCommand message)
        {
            var researcherToMove = message.Researcher;
            var destinationRootFolder = message.DestinationRootFolder;

            _logger.ProgressInfo("Researchers to move to '{1}': {0}", researcherToMove.Count, destinationRootFolder);

            for (var index = 0; index < researcherToMove.Count; index++)
            {
                var s = researcherToMove[index];
                var researcher = _researcherService.GetResearcher(s.ResearcherId);
                var destinationPath = Path.Combine(destinationRootFolder, _filenameBuilder.GetResearcherFolder(researcher));

                MoveSingleResearcher(researcher, s.SourcePath, destinationPath, index, researcherToMove.Count);
            }

            _logger.ProgressInfo("Finished moving to '{1}'. Researchers: {0}", researcherToMove.Count, destinationRootFolder);
        }
    }
}
