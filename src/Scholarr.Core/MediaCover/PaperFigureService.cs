using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NLog;
using Scholarr.Common.Disk;
using Scholarr.Common.EnvironmentInfo;
using Scholarr.Common.Extensions;
using Scholarr.Core.Books;
using Scholarr.Core.Books.Events;
using Scholarr.Core.Configuration;
using Scholarr.Core.MediaFiles;
using Scholarr.Core.MediaFiles.Events;
using Scholarr.Core.Messaging.Events;

namespace Scholarr.Core.MediaCover
{
    public interface IPaperFigureService
    {
        List<byte[]> GetFigures(int workId);

        // See Work.Figure. False when the PDF has no such figure.
        bool Choose(int workId, int? figure);
    }

    // Keeps one figure from each paper's PDF next to its covers (#121). An empty file means that the
    // PDF was read and has none, so it isn't read again until the paper gets another file.
    public class PaperFigureService :
        IPaperFigureService,
        IHandleAsync<TrackImportedEvent>,
        IHandleAsync<WorkFileDeletedEvent>,
        IHandleAsync<ResearcherRefreshCompleteEvent>
    {
        public const string FileName = "figure.jpg";

        // One PDF at a time: reading is heavy, and two events can be about the same paper
        private static readonly object ReadLock = new ();

        private readonly IPaperFigureReader _reader;
        private readonly IMediaFileService _mediaFileService;
        private readonly IWorkService _workService;
        private readonly IDiskProvider _diskProvider;
        private readonly IConfigService _configService;
        private readonly IEventAggregator _eventAggregator;
        private readonly Logger _logger;
        private readonly string _coverFolder;

        public PaperFigureService(IPaperFigureReader reader,
                                  IMediaFileService mediaFileService,
                                  IWorkService workService,
                                  IDiskProvider diskProvider,
                                  IAppFolderInfo appFolderInfo,
                                  IConfigService configService,
                                  IEventAggregator eventAggregator,
                                  Logger logger)
        {
            _reader = reader;
            _mediaFileService = mediaFileService;
            _workService = workService;
            _diskProvider = diskProvider;
            _configService = configService;
            _eventAggregator = eventAggregator;
            _logger = logger;
            _coverFolder = Path.Combine(appFolderInfo.GetMediaCoverPath(), "Books");
        }

        public List<byte[]> GetFigures(int workId)
        {
            var pdf = GetPdf(workId);

            return pdf == null ? new List<byte[]>() : _reader.ReadAll(pdf.Path);
        }

        public bool Choose(int workId, int? figure)
        {
            var pdf = GetPdf(workId);

            if (pdf == null)
            {
                return false;
            }

            lock (ReadLock)
            {
                var picture = figure == 0 ? null : _reader.Read(pdf.Path, figure ?? 1);

                if (picture == null && figure > 0)
                {
                    return false;
                }

                _workService.SetFigure(workId, figure);
                Save(GetPath(workId), picture);
            }

            _eventAggregator.PublishEvent(new PaperFigureUpdatedEvent(_workService.GetWork(workId)));

            return true;
        }

        public void HandleAsync(TrackImportedEvent message)
        {
            Update(message.WorkInfo.Work.Id);
        }

        public void HandleAsync(WorkFileDeletedEvent message)
        {
            var workId = message.WorkFile.WorkVersion?.Value?.WorkId;

            // An upgrade is followed by the import of the new file
            if (workId.HasValue && message.Reason != DeleteMediaFileReason.Upgrade)
            {
                Update(workId.Value);
            }
        }

        public void HandleAsync(ResearcherRefreshCompleteEvent message)
        {
            var workIds = _mediaFileService.GetFilesByResearcher(message.Researcher.Id)
                .Select(f => f.WorkVersion?.Value?.WorkId)
                .Where(id => id.HasValue)
                .Distinct()
                .ToList();

            workIds.ForEach(id => Update(id.Value));
        }

        private void Update(int workId)
        {
            if (workId == 0 || !_configService.ShowFiguresOnCards)
            {
                return;
            }

            try
            {
                lock (ReadLock)
                {
                    if (!UpdateFile(workId))
                    {
                        return;
                    }
                }

                _eventAggregator.PublishEvent(new PaperFigureUpdatedEvent(_workService.GetWork(workId)));
            }
            catch (Exception ex)
            {
                _logger.Warn(ex, "Couldn't update the figure of work {0}", workId);
            }
        }

        // Whether the figure changed
        private bool UpdateFile(int workId)
        {
            var figure = GetPath(workId);
            var exists = _diskProvider.FileExists(figure);

            var pdf = GetPdf(workId);

            if (pdf == null)
            {
                if (exists)
                {
                    ForgetPickedFigure(workId);
                    _diskProvider.DeleteFile(figure);
                }

                return exists;
            }

            // Not the file's own date, which can be set to the paper's publication date
            if ((exists && _diskProvider.FileGetLastWrite(figure) >= pdf.DateAdded) || !_diskProvider.FileExists(pdf.Path))
            {
                return false;
            }

            // Another PDF may have other figures; without a file, the choice was made for this one
            // and the covers were lost, for example by restoring a backup
            if (exists)
            {
                ForgetPickedFigure(workId);
            }

            var choice = _workService.GetWork(workId).Figure;
            var picture = choice == 0 ? null : _reader.Read(pdf.Path, choice ?? 1);

            _logger.Debug("{0} for {1}", picture == null ? "No figure" : "Saved a figure", pdf.Path);

            Save(figure, picture);

            return true;
        }

        private string GetPath(int workId)
        {
            return Path.Combine(_coverFolder, workId.ToString(), FileName);
        }

        private WorkFile GetPdf(int workId)
        {
            return _mediaFileService.GetFilesByWork(workId)
                .Where(f => Path.GetExtension(f.Path).EqualsIgnoreCase(".pdf"))
                .OrderByDescending(f => f.DateAdded)
                .FirstOrDefault();
        }

        // "No figure" stays
        private void ForgetPickedFigure(int workId)
        {
            if (_workService.GetWork(workId).Figure > 0)
            {
                _workService.SetFigure(workId, null);
            }
        }

        private void Save(string figure, byte[] picture)
        {
            _diskProvider.EnsureFolder(Path.GetDirectoryName(figure));

            using (var stream = new MemoryStream(picture ?? Array.Empty<byte>()))
            {
                _diskProvider.SaveStream(stream, figure);
            }

            // Writing nothing over an empty file would keep its old date
            _diskProvider.FileSetLastWriteTime(figure, DateTime.UtcNow);
        }
    }
}
