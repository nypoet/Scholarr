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
        List<RenameWorkFilePreview> GetRenamePreviews(int authorId);
        List<RenameWorkFilePreview> GetRenamePreviews(int authorId, int workId);
        void RenameFiles(List<WorkFile> workFiles, Author author);
    }

    public class RenameWorkFileService : IRenameWorkFileService, IExecute<RenameFilesCommand>, IExecute<RenameAuthorCommand>
    {
        private readonly IAuthorService _authorService;
        private readonly IMediaFileService _mediaFileService;
        private readonly IMoveWorkFiles _workFileMover;
        private readonly IEventAggregator _eventAggregator;
        private readonly IBuildFileNames _filenameBuilder;
        private readonly IDiskProvider _diskProvider;
        private readonly Logger _logger;

        public RenameWorkFileService(IAuthorService authorService,
                                        IMediaFileService mediaFileService,
                                        IMoveWorkFiles workFileMover,
                                        IEventAggregator eventAggregator,
                                        IBuildFileNames filenameBuilder,
                                        IDiskProvider diskProvider,
                                        Logger logger)
        {
            _authorService = authorService;
            _mediaFileService = mediaFileService;
            _workFileMover = workFileMover;
            _eventAggregator = eventAggregator;
            _filenameBuilder = filenameBuilder;
            _diskProvider = diskProvider;
            _logger = logger;
        }

        public List<RenameWorkFilePreview> GetRenamePreviews(int authorId)
        {
            var author = _authorService.GetAuthor(authorId);
            var files = _mediaFileService.GetFilesByAuthor(authorId);

            _logger.Trace($"got {files.Count} files");

            return GetPreviews(author, files)
                .OrderByDescending(e => e.BookId)
                .ThenBy(e => e.ExistingPath)
                .ToList();
        }

        public List<RenameWorkFilePreview> GetRenamePreviews(int authorId, int workId)
        {
            var author = _authorService.GetAuthor(authorId);
            var files = _mediaFileService.GetFilesByWork(workId);

            return GetPreviews(author, files)
                .OrderBy(e => e.ExistingPath).ToList();
        }

        private IEnumerable<RenameWorkFilePreview> GetPreviews(Author author, List<WorkFile> files)
        {
            var counts = files.GroupBy(x => x.EditionId).ToDictionary(g => g.Key, g => g.Count());

            foreach (var f in files)
            {
                var file = f;
                file.PartCount = counts[file.EditionId];

                var work = file.Edition.Value;
                var workFilePath = file.Path;

                if (work == null)
                {
                    _logger.Warn("File ({0}) is not linked to a book", workFilePath);
                    continue;
                }

                var newName = _filenameBuilder.BuildWorkFileName(author, work, file);

                _logger.Trace($"got name {newName}");

                var newPath = _filenameBuilder.BuildWorkFilePath(author, work, newName, Path.GetExtension(workFilePath));

                _logger.Trace($"got path {newPath}");

                if (!workFilePath.PathEquals(newPath, StringComparison.Ordinal))
                {
                    yield return new RenameWorkFilePreview
                    {
                        AuthorId = author.Id,
                        BookId = work.Id,
                        BookFileId = file.Id,
                        ExistingPath = file.Path,
                        NewPath = newPath
                    };
                }
            }
        }

        // Also moves files that are in another folder into the author's
        public void RenameFiles(List<WorkFile> workFiles, Author author)
        {
            var allFiles = _mediaFileService.GetFilesByAuthor(author.Id);
            var counts = allFiles.GroupBy(x => x.EditionId).ToDictionary(g => g.Key, g => g.Count());
            var renamed = new List<RenamedWorkFile>();

            foreach (var workFile in workFiles)
            {
                var previousPath = workFile.Path;
                workFile.PartCount = counts[workFile.EditionId];

                try
                {
                    _logger.Debug("Renaming book file: {0}", workFile);
                    _workFileMover.MoveWorkFile(workFile, author);

                    _mediaFileService.Update(workFile);

                    renamed.Add(new RenamedWorkFile
                    {
                        WorkFile = workFile,
                        PreviousPath = previousPath
                    });

                    _logger.Debug("Renamed book file: {0}", workFile);

                    _eventAggregator.PublishEvent(new WorkFileRenamedEvent(author, workFile, previousPath));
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
                _eventAggregator.PublishEvent(new AuthorRenamedEvent(author, renamed));

                _logger.Debug("Removing Empty Subfolders from: {0}", author.Path);
                _diskProvider.RemoveEmptySubfolders(author.Path);
            }
        }

        public void Execute(RenameFilesCommand message)
        {
            var author = _authorService.GetAuthor(message.AuthorId);
            var workFiles = _mediaFileService.Get(message.Files);

            _logger.ProgressInfo("Renaming {0} files for {1}", workFiles.Count, author.Name);
            RenameFiles(workFiles, author);
            _logger.ProgressInfo("Selected files renamed for {0}", author.Name);
        }

        public void Execute(RenameAuthorCommand message)
        {
            _logger.Debug("Renaming all files for selected author");
            var authorToRename = _authorService.GetAuthors(message.AuthorIds);

            foreach (var author in authorToRename)
            {
                var workFiles = _mediaFileService.GetFilesByAuthor(author.Id);
                _logger.ProgressInfo("Renaming all files for {0}", author.Name);
                RenameFiles(workFiles, author);
                _logger.ProgressInfo("All files renamed for {0}", author.Name);
            }
        }
    }
}
