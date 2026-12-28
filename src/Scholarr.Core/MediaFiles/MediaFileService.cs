using System;
using System.Collections.Generic;
using System.IO.Abstractions;
using System.Linq;
using NLog;
using Scholarr.Common;
using Scholarr.Core.Books.Events;
using Scholarr.Core.Datastore.Events;
using Scholarr.Core.MediaFiles.Events;
using Scholarr.Core.Messaging.Events;
using Scholarr.Core.RootFolders;

namespace Scholarr.Core.MediaFiles
{
    public interface IMediaFileService
    {
        WorkFile Add(WorkFile workFile);
        void AddMany(List<WorkFile> workFiles);
        void Update(WorkFile workFile);
        void Update(List<WorkFile> workFiles);
        void Delete(WorkFile workFile, DeleteMediaFileReason reason);
        void DeleteMany(List<WorkFile> workFiles, DeleteMediaFileReason reason);
        void ForgetFiles(List<WorkFile> workFiles);
        List<WorkFile> GetLinkedFiles();
        List<WorkFile> GetFilesByResearcher(int researcherId);
        List<WorkFile> GetLinkedFiles(int researcherId);
        List<WorkFile> GetFilesByResearcherMetadataId(int researcherMetadataId);
        List<WorkFile> GetFilesByWork(int workId);
        List<WorkFile> GetFilesByWorkVersion(int workVersionId);
        List<WorkFile> GetUnmappedFiles();
        List<IFileInfo> FilterUnchangedFiles(List<IFileInfo> files, FilterFilesType filter);
        WorkFile Get(int id);
        List<WorkFile> Get(IEnumerable<int> ids);
        List<WorkFile> GetFilesWithBasePath(string path);
        List<WorkFile> GetFileWithPath(List<string> path);
        WorkFile GetFileWithPath(string path);
        void UpdateMediaInfo(List<WorkFile> workFiles);
    }

    public class MediaFileService : IMediaFileService,
        IHandle<ResearcherMovedEvent>,
        IHandleAsync<WorkDeletedEvent>,
        IHandleAsync<ModelEvent<RootFolder>>
    {
        private readonly IEventAggregator _eventAggregator;
        private readonly IMediaFileRepository _mediaFileRepository;
        private readonly Logger _logger;

        public MediaFileService(IMediaFileRepository mediaFileRepository, IEventAggregator eventAggregator, Logger logger)
        {
            _mediaFileRepository = mediaFileRepository;
            _eventAggregator = eventAggregator;
            _logger = logger;
        }

        public WorkFile Add(WorkFile workFile)
        {
            var addedFile = _mediaFileRepository.Insert(workFile);
            _eventAggregator.PublishEvent(new WorkFileAddedEvent(addedFile));
            return addedFile;
        }

        public void AddMany(List<WorkFile> workFiles)
        {
            _mediaFileRepository.InsertMany(workFiles);
            foreach (var addedFile in workFiles)
            {
                _eventAggregator.PublishEvent(new WorkFileAddedEvent(addedFile));
            }
        }

        public void Update(WorkFile workFile)
        {
            _mediaFileRepository.Update(workFile);
        }

        public void Update(List<WorkFile> workFiles)
        {
            _mediaFileRepository.UpdateMany(workFiles);
        }

        public void Delete(WorkFile workFile, DeleteMediaFileReason reason)
        {
            _mediaFileRepository.Delete(workFile);

            // If the trackfile wasn't mapped to a track, don't publish an event
            if (workFile.VersionId > 0)
            {
                _eventAggregator.PublishEvent(new WorkFileDeletedEvent(workFile, reason));
            }
        }

        public void DeleteMany(List<WorkFile> workFiles, DeleteMediaFileReason reason)
        {
            _mediaFileRepository.DeleteMany(workFiles);

            // publish events where trackfile was mapped to a track
            foreach (var workFile in workFiles.Where(x => x.VersionId > 0))
            {
                _eventAggregator.PublishEvent(new WorkFileDeletedEvent(workFile, reason));
            }
        }

        // For files that went with their researcher, whose own event tells everyone else (#146)
        public void ForgetFiles(List<WorkFile> workFiles)
        {
            _mediaFileRepository.DeleteMany(workFiles);
        }

        public List<IFileInfo> FilterUnchangedFiles(List<IFileInfo> files, FilterFilesType filter)
        {
            if (filter == FilterFilesType.None)
            {
                return files;
            }

            _logger.Debug($"Filtering {files.Count} files for unchanged files");

            var knownFiles = GetFileWithPath(files.Select(x => x.FullName).ToList());
            _logger.Trace($"Got {knownFiles.Count} existing files");

            if (!knownFiles.Any())
            {
                return files;
            }

            var combined = files
                .Join(knownFiles,
                      f => f.FullName,
                      af => af.Path,
                      (f, af) => new { DiskFile = f, DbFile = af },
                      PathEqualityComparer.Instance)
                .ToList();
            _logger.Trace($"Matched paths for {combined.Count} files");

            List<IFileInfo> unwanted = null;
            if (filter == FilterFilesType.Known)
            {
                unwanted = combined
                    .Where(x => x.DiskFile.Length == x.DbFile.Size &&
                           Math.Abs((x.DiskFile.LastWriteTimeUtc - x.DbFile.Modified.ToUniversalTime()).TotalSeconds) <= 1)
                    .Select(x => x.DiskFile)
                    .ToList();
                _logger.Trace($"{unwanted.Count} unchanged existing files");
            }
            else if (filter == FilterFilesType.Matched)
            {
                unwanted = combined
                    .Where(x => x.DiskFile.Length == x.DbFile.Size &&
                           Math.Abs((x.DiskFile.LastWriteTimeUtc - x.DbFile.Modified.ToUniversalTime()).TotalSeconds) <= 1 &&
                           (x.DbFile.WorkVersion == null || (x.DbFile.WorkVersion.IsLoaded && x.DbFile.WorkVersion.Value != null)))
                    .Select(x => x.DiskFile)
                    .ToList();
                _logger.Trace($"{unwanted.Count} unchanged and matched files");
            }
            else
            {
                throw new ArgumentException("Unrecognised value of FilterFilesType filter");
            }

            return files.Except(unwanted).ToList();
        }

        public WorkFile Get(int id)
        {
            return _mediaFileRepository.Get(id);
        }

        public List<WorkFile> Get(IEnumerable<int> ids)
        {
            return _mediaFileRepository.Get(ids).ToList();
        }

        public List<WorkFile> GetFilesWithBasePath(string path)
        {
            return _mediaFileRepository.GetFilesWithBasePath(path);
        }

        public List<WorkFile> GetFileWithPath(List<string> path)
        {
            return _mediaFileRepository.GetFileWithPath(path);
        }

        public WorkFile GetFileWithPath(string path)
        {
            return _mediaFileRepository.GetFileWithPath(path);
        }

        public List<WorkFile> GetLinkedFiles()
        {
            return _mediaFileRepository.GetLinkedFiles();
        }

        public List<WorkFile> GetFilesByResearcher(int researcherId)
        {
            return _mediaFileRepository.GetFilesByResearcher(researcherId);
        }

        // With the files of shared works, which are in their home researcher's folder. Only for
        // display: renaming, moving and scanning use GetFilesByAuthor.
        public List<WorkFile> GetLinkedFiles(int researcherId)
        {
            return _mediaFileRepository.GetLinkedFiles(researcherId);
        }

        public List<WorkFile> GetFilesByResearcherMetadataId(int researcherMetadataId)
        {
            return _mediaFileRepository.GetFilesByResearcherMetadataId(researcherMetadataId);
        }

        public List<WorkFile> GetFilesByWork(int workId)
        {
            return _mediaFileRepository.GetFilesByWork(workId);
        }

        public List<WorkFile> GetFilesByWorkVersion(int workVersionId)
        {
            return _mediaFileRepository.GetFilesByWorkVersion(workVersionId);
        }

        public List<WorkFile> GetUnmappedFiles()
        {
            return _mediaFileRepository.GetUnmappedFiles();
        }

        public void UpdateMediaInfo(List<WorkFile> workFiles)
        {
            _mediaFileRepository.SetFields(workFiles, t => t.MediaInfo);
        }

        public void Handle(ResearcherMovedEvent message)
        {
            var files = _mediaFileRepository.GetFilesWithBasePath(message.SourcePath);

            foreach (var file in files)
            {
                var newPath = message.DestinationPath + file.Path.Substring(message.SourcePath.Length);
                file.Path = newPath;
            }

            Update(files);
        }

        public void HandleAsync(WorkDeletedEvent message)
        {
            if (message.DeleteFiles)
            {
                _mediaFileRepository.DeleteMany(message.Work.WorkFiles.Value.Select(f => f.Id));
            }

            _mediaFileRepository.UnlinkOrphanedFiles();
        }

        public void HandleAsync(ModelEvent<RootFolder> message)
        {
            if (message.Action == ModelAction.Deleted)
            {
                var files = GetFilesWithBasePath(message.Model.Path);
                DeleteMany(files, DeleteMediaFileReason.Manual);
            }
        }
    }
}
