using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Scholarr.Common.Extensions;
using Scholarr.Core.AuthorStats;
using Scholarr.Core.Books;
using Scholarr.Core.Books.Events;
using Scholarr.Core.Datastore.Events;
using Scholarr.Core.DecisionEngine.Specifications;
using Scholarr.Core.Download;
using Scholarr.Core.MediaCover;
using Scholarr.Core.MediaFiles;
using Scholarr.Core.MediaFiles.Events;
using Scholarr.Core.Messaging.Events;
using Scholarr.Core.Validation;
using Scholarr.Core.Validation.Paths;
using Scholarr.Http;
using Scholarr.Http.REST;
using Scholarr.Http.REST.Attributes;
using Scholarr.SignalR;

namespace Scholarr.Api.V1.Books
{
    [V1ApiController]
    [V1ApiController("work")]
    public class BookController : BookControllerWithSignalR,
        IHandle<BookGrabbedEvent>,
        IHandle<BookEditedEvent>,
        IHandle<BookUpdatedEvent>,
        IHandle<BookDeletedEvent>,
        IHandle<BookImportedEvent>,
        IHandle<TrackImportedEvent>,
        IHandle<BookFileDeletedEvent>,
        IHandle<PaperFigureUpdatedEvent>
    {
        protected readonly IAuthorService _authorService;
        protected readonly IEditionService _editionService;
        protected readonly IAddBookService _addBookService;
        private readonly IHandOverSharedWorks _handOverSharedWorks;
        private readonly IMergedWorks _mergedWorks;
        private readonly IPaperFigureService _paperFigureService;

        public BookController(IAuthorService authorService,
                          IBookService bookService,
                          IAddBookService addBookService,
                          IEditionService editionService,
                          IHandOverSharedWorks handOverSharedWorks,
                          IMergedWorks mergedWorks,
                          IPaperFigureService paperFigureService,
                          ISeriesBookLinkService seriesBookLinkService,
                          IAuthorStatisticsService authorStatisticsService,
                          IMapCoversToLocal coverMapper,
                          IUpgradableSpecification upgradableSpecification,
                          IBroadcastSignalRMessage signalRBroadcaster,
                          QualityProfileExistsValidator qualityProfileExistsValidator,
                          MetadataProfileExistsValidator metadataProfileExistsValidator)

        : base(bookService, seriesBookLinkService, authorStatisticsService, coverMapper, upgradableSpecification, signalRBroadcaster)
        {
            _authorService = authorService;
            _editionService = editionService;
            _addBookService = addBookService;
            _handOverSharedWorks = handOverSharedWorks;
            _mergedWorks = mergedWorks;
            _paperFigureService = paperFigureService;

            PostValidator.RuleFor(s => s.ForeignBookId).NotEmpty();
            PostValidator.RuleFor(s => s.Author.QualityProfileId).SetValidator(qualityProfileExistsValidator);
            PostValidator.RuleFor(s => s.Author.MetadataProfileId).SetValidator(metadataProfileExistsValidator);
            PostValidator.RuleFor(s => s.Author.RootFolderPath).IsValidPath().When(s => s.Author.Path.IsNullOrWhiteSpace());
            PostValidator.RuleFor(s => s.Author.ForeignAuthorId).NotEmpty();
        }

        [HttpGet]
        public List<BookResource> GetBooks([FromQuery]int? authorId,
            [FromQuery]List<int> bookIds,
            [FromQuery]string titleSlug,
            [FromQuery]bool includeAllAuthorBooks = false)
        {
            if (!authorId.HasValue && !bookIds.Any() && titleSlug.IsNullOrWhiteSpace())
            {
                var editionTask = Task.Run(() => _editionService.GetAllMonitoredEditions());
                var metadataTask = Task.Run(() => _authorService.GetAllAuthors());
                var books = _bookService.GetAllBooks();

                var editions = editionTask.GetAwaiter().GetResult().GroupBy(x => x.BookId).ToDictionary(x => x.Key, y => y.ToList());

                var authors = metadataTask.GetAwaiter().GetResult().ToDictionary(x => x.AuthorMetadataId);

                foreach (var book in books)
                {
                    book.Author = authors[book.AuthorMetadataId];
                    if (editions.TryGetValue(book.Id, out var bookEditions))
                    {
                        book.Editions = bookEditions;
                    }
                    else
                    {
                        book.Editions = new List<Edition>();
                    }
                }

                return MapToResource(books, false);
            }

            if (authorId.HasValue)
            {
                var books = _bookService.GetLinkedBooks(authorId.Value);

                var authors = books.Select(x => x.AuthorMetadataId)
                    .Distinct()
                    .ToDictionary(x => x, x => _authorService.GetAuthorByMetadataId(x));
                var editions = _editionService.GetEditionsByBook(books.Select(x => x.Id).ToList())
                    .GroupBy(x => x.BookId)
                    .ToDictionary(x => x.Key, y => y.ToList());

                foreach (var book in books)
                {
                    book.Author = authors[book.AuthorMetadataId];
                    if (editions.TryGetValue(book.Id, out var bookEditions))
                    {
                        book.Editions = bookEditions;
                    }
                    else
                    {
                        book.Editions = new List<Edition>();
                    }
                }

                return MapToResource(books, false);
            }

            if (titleSlug.IsNotNullOrWhiteSpace())
            {
                var book = _bookService.FindBySlug(titleSlug);

                if (book == null)
                {
                    return MapToResource(new List<Book>(), false);
                }

                if (includeAllAuthorBooks)
                {
                    return MapToResource(_bookService.GetBooksByAuthor(book.AuthorId), false);
                }
                else
                {
                    return MapToResource(new List<Book> { book }, false);
                }
            }

            return MapToResource(_bookService.GetBooks(bookIds), false);
        }

        [HttpGet("{id:int}/overview")]
        public object Overview(int id)
        {
            var overview = _editionService.GetEditionsByBook(id).Single(x => x.Monitored).Overview;
            return new
            {
                id,
                overview
            };
        }

        [HttpGet("{id:int}/figures")]
        public BookFiguresResource GetFigures(int id)
        {
            return new BookFiguresResource
            {
                Selected = _bookService.GetBook(id).Figure ?? 1,
                Figures = _paperFigureService.GetFigures(id).Select(f => "data:image/jpeg;base64," + Convert.ToBase64String(f)).ToList()
            };
        }

        [HttpPut("{id:int}/figure")]
        public IActionResult ChooseFigure(int id, [FromBody] ChooseFigureResource resource)
        {
            if (resource.Figure < 0 || !_paperFigureService.Choose(id, resource.Figure))
            {
                throw new BadRequestException("The paper's PDF has no such figure");
            }

            return Accepted();
        }

        [RestPostById]
        public ActionResult<BookResource> AddBook(BookResource bookResource)
        {
            var book = _addBookService.AddBook(bookResource.ToModel());

            return Created(book.Id);
        }

        [RestPutById]
        public ActionResult<BookResource> UpdateBook(BookResource bookResource)
        {
            // A different researcher moves the work and its files (#91). First, so that a refused
            // move saves nothing.
            if (bookResource.AuthorId > 0)
            {
                _handOverSharedWorks.MoveTo(bookResource.Id, bookResource.AuthorId);
            }

            var book = _bookService.GetBook(bookResource.Id);

            var model = bookResource.ToModel(book);

            _bookService.UpdateBook(model);
            _editionService.UpdateMany(model.Editions.Value);

            BroadcastResourceChange(ModelAction.Updated, model.Id);

            return Accepted(model.Id);
        }

        [RestDeleteById]
        public void DeleteBook(int id, bool deleteFiles = false, bool addImportListExclusion = false)
        {
            _bookService.DeleteBook(id, deleteFiles, addImportListExclusion);
        }

        [HttpPut("monitor")]
        public IActionResult SetBooksMonitored([FromBody]BooksMonitoredResource resource)
        {
            _bookService.SetMonitored(resource.BookIds, resource.Monitored);

            if (resource.BookIds.Count == 1)
            {
                _bookService.SetBookMonitored(resource.BookIds.First(), resource.Monitored);
            }
            else
            {
                _bookService.SetMonitored(resource.BookIds, resource.Monitored);
            }

            return Accepted(MapToResource(_bookService.GetBooks(resource.BookIds), false));
        }

        [NonAction]
        public void Handle(BookGrabbedEvent message)
        {
            foreach (var book in message.Book.Books)
            {
                var resource = book.ToResource();
                resource.Grabbed = true;

                BroadcastResourceChange(ModelAction.Updated, resource);
            }
        }

        protected override BookResource MapToResource(Book book, bool includeAuthor)
        {
            var resource = base.MapToResource(book, includeAuthor);
            AddMergedPreprints(new List<BookResource> { resource });

            return resource;
        }

        protected override List<BookResource> MapToResource(List<Book> books, bool includeAuthor)
        {
            var resources = base.MapToResource(books, includeAuthor);
            AddMergedPreprints(resources);

            return resources;
        }

        // Always a list, so that the page's note goes away after a split
        private void AddMergedPreprints(List<BookResource> resources)
        {
            var preprints = _mergedWorks.Preprints(resources.Select(r => r.ForeignBookId));

            resources.ForEach(r => r.MergedPreprints = preprints[r.ForeignBookId]
                .Select(m => new MergedPreprintResource { ForeignBookId = m.ForeignBookId, Title = m.Title, ReleaseDate = m.ReleaseDate })
                .ToList());
        }

        [NonAction]
        public void Handle(BookEditedEvent message)
        {
            BroadcastResourceChange(ModelAction.Updated, MapToResource(message.Book, true));
        }

        [NonAction]
        public void Handle(BookUpdatedEvent message)
        {
            BroadcastResourceChange(ModelAction.Updated, MapToResource(message.Book, true));
        }

        [NonAction]
        public void Handle(BookDeletedEvent message)
        {
            BroadcastResourceChange(ModelAction.Deleted, message.Book.ToResource());
        }

        [NonAction]
        public void Handle(BookImportedEvent message)
        {
            BroadcastResourceChange(ModelAction.Updated, MapToResource(message.Book, true));
        }

        [NonAction]
        public void Handle(TrackImportedEvent message)
        {
            BroadcastResourceChange(ModelAction.Updated, message.BookInfo.Book.ToResource());
        }

        [NonAction]
        public void Handle(BookFileDeletedEvent message)
        {
            if (message.Reason == DeleteMediaFileReason.Upgrade)
            {
                return;
            }

            BroadcastResourceChange(ModelAction.Updated, MapToResource(message.BookFile.Edition.Value.Book.Value, true));
        }

        [NonAction]
        public void Handle(PaperFigureUpdatedEvent message)
        {
            var resource = MapToResource(message.Book, true);

            // Empty values are left out of messages, so an open page would keep the old figure
            resource.FigureUrl ??= string.Empty;

            BroadcastResourceChange(ModelAction.Updated, resource);
        }
    }
}
