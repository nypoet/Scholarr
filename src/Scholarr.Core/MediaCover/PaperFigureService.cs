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
        List<byte[]> GetFigures(int bookId);

        // See Book.Figure. False when the PDF has no such figure.
        bool Choose(int bookId, int? figure);
    }

    // Keeps one figure from each paper's PDF next to its covers (#121). An empty file means that the
    // PDF was read and has none, so it isn't read again until the paper gets another file.
    public class PaperFigureService :
        IPaperFigureService,
        IHandleAsync<TrackImportedEvent>,
        IHandleAsync<BookFileDeletedEvent>,
        IHandleAsync<AuthorRefreshCompleteEvent>
    {
        public const string FileName = "figure.jpg";

        // One PDF at a time: reading is heavy, and two events can be about the same paper
        private static readonly object ReadLock = new ();

        private readonly IPaperFigureReader _reader;
        private readonly IMediaFileService _mediaFileService;
        private readonly IBookService _bookService;
        private readonly IDiskProvider _diskProvider;
        private readonly IConfigService _configService;
        private readonly IEventAggregator _eventAggregator;
        private readonly Logger _logger;
        private readonly string _coverFolder;

        public PaperFigureService(IPaperFigureReader reader,
                                  IMediaFileService mediaFileService,
                                  IBookService bookService,
                                  IDiskProvider diskProvider,
                                  IAppFolderInfo appFolderInfo,
                                  IConfigService configService,
                                  IEventAggregator eventAggregator,
                                  Logger logger)
        {
            _reader = reader;
            _mediaFileService = mediaFileService;
            _bookService = bookService;
            _diskProvider = diskProvider;
            _configService = configService;
            _eventAggregator = eventAggregator;
            _logger = logger;
            _coverFolder = Path.Combine(appFolderInfo.GetMediaCoverPath(), "Books");
        }

        public List<byte[]> GetFigures(int bookId)
        {
            var pdf = GetPdf(bookId);

            return pdf == null ? new List<byte[]>() : _reader.ReadAll(pdf.Path);
        }

        public bool Choose(int bookId, int? figure)
        {
            var pdf = GetPdf(bookId);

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

                _bookService.SetFigure(bookId, figure);
                Save(GetPath(bookId), picture);
            }

            _eventAggregator.PublishEvent(new PaperFigureUpdatedEvent(_bookService.GetBook(bookId)));

            return true;
        }

        public void HandleAsync(TrackImportedEvent message)
        {
            Update(message.BookInfo.Book.Id);
        }

        public void HandleAsync(BookFileDeletedEvent message)
        {
            var bookId = message.BookFile.Edition?.Value?.BookId;

            // An upgrade is followed by the import of the new file
            if (bookId.HasValue && message.Reason != DeleteMediaFileReason.Upgrade)
            {
                Update(bookId.Value);
            }
        }

        public void HandleAsync(AuthorRefreshCompleteEvent message)
        {
            var bookIds = _mediaFileService.GetFilesByAuthor(message.Author.Id)
                .Select(f => f.Edition?.Value?.BookId)
                .Where(id => id.HasValue)
                .Distinct()
                .ToList();

            bookIds.ForEach(id => Update(id.Value));
        }

        private void Update(int bookId)
        {
            if (bookId == 0 || !_configService.ShowFiguresOnCards)
            {
                return;
            }

            try
            {
                lock (ReadLock)
                {
                    if (!UpdateFile(bookId))
                    {
                        return;
                    }
                }

                _eventAggregator.PublishEvent(new PaperFigureUpdatedEvent(_bookService.GetBook(bookId)));
            }
            catch (Exception ex)
            {
                _logger.Warn(ex, "Couldn't update the figure of work {0}", bookId);
            }
        }

        // Whether the figure changed
        private bool UpdateFile(int bookId)
        {
            var figure = GetPath(bookId);
            var exists = _diskProvider.FileExists(figure);

            var pdf = GetPdf(bookId);

            if (pdf == null)
            {
                if (exists)
                {
                    ForgetPickedFigure(bookId);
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
                ForgetPickedFigure(bookId);
            }

            var choice = _bookService.GetBook(bookId).Figure;
            var picture = choice == 0 ? null : _reader.Read(pdf.Path, choice ?? 1);

            _logger.Debug("{0} for {1}", picture == null ? "No figure" : "Saved a figure", pdf.Path);

            Save(figure, picture);

            return true;
        }

        private string GetPath(int bookId)
        {
            return Path.Combine(_coverFolder, bookId.ToString(), FileName);
        }

        private BookFile GetPdf(int bookId)
        {
            return _mediaFileService.GetFilesByBook(bookId)
                .Where(f => Path.GetExtension(f.Path).EqualsIgnoreCase(".pdf"))
                .OrderByDescending(f => f.DateAdded)
                .FirstOrDefault();
        }

        // "No figure" stays
        private void ForgetPickedFigure(int bookId)
        {
            if (_bookService.GetBook(bookId).Figure > 0)
            {
                _bookService.SetFigure(bookId, null);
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
