using System;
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
    // Keeps one figure from each paper's PDF next to its covers (#121). An empty file means that the
    // PDF was read and has none, so it isn't read again until the paper gets another file.
    public class PaperFigureService :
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
            var figure = Path.Combine(_coverFolder, bookId.ToString(), FileName);
            var exists = _diskProvider.FileExists(figure);

            var pdf = _mediaFileService.GetFilesByBook(bookId)
                .Where(f => Path.GetExtension(f.Path).EqualsIgnoreCase(".pdf"))
                .OrderByDescending(f => f.DateAdded)
                .FirstOrDefault();

            if (pdf == null)
            {
                if (exists)
                {
                    _diskProvider.DeleteFile(figure);
                }

                return exists;
            }

            // Not the file's own date, which can be set to the paper's publication date
            if ((exists && _diskProvider.FileGetLastWrite(figure) >= pdf.DateAdded) || !_diskProvider.FileExists(pdf.Path))
            {
                return false;
            }

            var picture = _reader.Read(pdf.Path);

            _logger.Debug("{0} in {1}", picture == null ? "No figure" : "Found a figure", pdf.Path);

            _diskProvider.EnsureFolder(Path.GetDirectoryName(figure));

            using (var stream = new MemoryStream(picture ?? Array.Empty<byte>()))
            {
                _diskProvider.SaveStream(stream, figure);
            }

            // Writing nothing over an empty file would keep its old date
            _diskProvider.FileSetLastWriteTime(figure, DateTime.UtcNow);

            return true;
        }
    }
}
