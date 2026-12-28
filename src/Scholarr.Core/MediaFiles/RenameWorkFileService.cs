using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NLog;
using Scholarr.Common.Disk;
using Scholarr.Common.Extensions;
using Scholarr.Common.Instrumentation.Extensions;
using Scholarr.Core.Books;
using Scholarr.Core.MediaFiles.Commands;
using Scholarr.Core.MediaFiles.Events;
using Scholarr.Core.Messaging.Commands;
using Scholarr.Core.Messaging.Events;
using Scholarr.Core.Organizer;

namespace Scholarr.Core.MediaFiles
{
    public interface IRenameWorkFileService
    {
        List<RenameWorkFilePreview> GetRenamePreviews(int researcherId);
        List<RenameWorkFilePreview> GetRenamePreviews(int researcherId, int workId);
        void RenameFiles(List<WorkFile> workFiles, Researcher researcher);
    }

    public class RenameWorkFileService : IRenameWorkFileService, IExecute<RenameFilesCommand>, IExecute<RenameResearcherCommand>
    {
        private readonly IResearcherService _researcherService;
        private readonly IMediaFileService _mediaFileService;
        private readonly IMoveWorkFiles _workFileMover;
        private readonly IEventAggregator _eventAggregator;
        private readonly IBuildFileNames _filenameBuilder;
        private readonly IDiskProvider _diskProvider;
        private readonly Logger _logger;

        public RenameWorkFileService(IResearcherService researcherService,
                                        IMediaFileService mediaFileService,
                                        IMoveWorkFiles workFileMover,
                                        IEventAggregator eventAggregator,
                                        IBuildFileNames filenameBuilder,
                                        IDiskProvider diskProvider,
                                        Logger logger)
        {
            _researcherService = researcherService;
            _mediaFileService = mediaFileService;
            _workFileMover = workFileMover;
            _eventAggregator = eventAggregator;
            _filenameBuilder = filenameBuilder;
            _diskProvider = diskProvider;
            _logger = logger;
        }

        public List<RenameWorkFilePreview> GetRenamePreviews(int researcherId)
        {
            var researcher = _researcherService.GetResearcher(researcherId);
            var files = _mediaFileService.GetFilesByResearcher(researcherId);

            _logger.Trace($"got {files.Count} files");

            return GetPreviews(researcher, files)
                .OrderByDescending(e => e.WorkId)
                .ThenBy(e => e.ExistingPath)
                .ToList();
        }

        public List<RenameWorkFilePreview> GetRenamePreviews(int researcherId, int workId)
        {
            var researcher = _researcherService.GetResearcher(researcherId);
            var files = _mediaFileService.GetFilesByWork(workId);

            return GetPreviews(researcher, files)
                .OrderBy(e => e.ExistingPath).ToList();
        }

        private IEnumerable<RenameWorkFilePreview> GetPreviews(Researcher researcher, List<WorkFile> files)
        {
            var counts = files.GroupBy(x => x.VersionId).ToDictionary(g => g.Key, g => g.Count());

            foreach (var f in files)
            {
                var file = f;
                file.PartCount = counts[file.VersionId];

                var work = file.WorkVersion.Value;
                var workFilePath = file.Path;

                if (work == null)
                {
                    _logger.Warn("File ({0}) is not linked to a work", workFilePath);
                    continue;
                }

                var newName = _filenameBuilder.BuildWorkFileName(researcher, work, file);

                _logger.Trace($"got name {newName}");

                var newPath = _filenameBuilder.BuildWorkFilePath(researcher, work, newName, Path.GetExtension(workFilePath));

                _logger.Trace($"got path {newPath}");

                if (!workFilePath.PathEquals(newPath, StringComparison.Ordinal))
                {
                    yield return new RenameWorkFilePreview
                    {
                        ResearcherId = researcher.Id,
                        WorkId = work.Id,
                        WorkFileId = file.Id,
                        ExistingPath = file.Path,
                        NewPath = newPath
                    };
                }
            }
        }

        // Also moves files that are in another folder into the researcher's
        public void RenameFiles(List<WorkFile> workFiles, Researcher researcher)
        {
            var allFiles = _mediaFileService.GetFilesByResearcher(researcher.Id);
            var counts = allFiles.GroupBy(x => x.VersionId).ToDictionary(g => g.Key, g => g.Count());
            var renamed = new List<RenamedWorkFile>();

            foreach (var workFile in workFiles)
            {
                var previousPath = workFile.Path;
                workFile.PartCount = counts[workFile.VersionId];

                try
                {
                    _logger.Debug("Renaming work file: {0}", workFile);
                    _workFileMover.MoveWorkFile(workFile, researcher);

                    _mediaFileService.Update(workFile);

                    renamed.Add(new RenamedWorkFile
                    {
                        WorkFile = workFile,
                        PreviousPath = previousPath
                    });

                    _logger.Debug("Renamed work file: {0}", workFile);

                    _eventAggregator.PublishEvent(new WorkFileRenamedEvent(researcher, workFile, previousPath));
                }
                catch (FileAlreadyExistsException ex)
                {
                    _logger.Warn("File not renamed, there is already a file at the destination: {0}", ex.Filename);
                }
                catch (SameFilenameException ex)
                {
                    _logger.Debug("File not renamed, source and destination are the same: {0}", ex.Filename);
                }
                catch (Exception ex)
                {
                    _logger.Error(ex, "Failed to rename file {0}", previousPath);
                }
            }

            if (renamed.Any())
            {
                _eventAggregator.PublishEvent(new ResearcherRenamedEvent(researcher, renamed));

                _logger.Debug("Removing Empty Subfolders from: {0}", researcher.Path);
                _diskProvider.RemoveEmptySubfolders(researcher.Path);
            }
        }

        public void Execute(RenameFilesCommand message)
        {
            var researcher = _researcherService.GetResearcher(message.ResearcherId);
            var workFiles = _mediaFileService.Get(message.Files);

            _logger.ProgressInfo("Renaming {0} files for {1}", workFiles.Count, researcher.Name);
            RenameFiles(workFiles, researcher);
            _logger.ProgressInfo("Selected files renamed for {0}", researcher.Name);
        }

        public void Execute(RenameResearcherCommand message)
        {
            _logger.Debug("Renaming all files for selected researcher");
            var researcherToRename = _researcherService.GetResearchers(message.ResearcherIds);

            foreach (var researcher in researcherToRename)
            {
                var workFiles = _mediaFileService.GetFilesByResearcher(researcher.Id);
                _logger.ProgressInfo("Renaming all files for {0}", researcher.Name);
                RenameFiles(workFiles, researcher);
                _logger.ProgressInfo("All files renamed for {0}", researcher.Name);
            }
        }
    }
}
