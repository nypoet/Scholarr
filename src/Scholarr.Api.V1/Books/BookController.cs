using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Scholarr.Common.Extensions;
using Scholarr.Core.Books;
using Scholarr.Core.Books.Events;
using Scholarr.Core.Datastore.Events;
using Scholarr.Core.DecisionEngine.Specifications;
using Scholarr.Core.Download;
using Scholarr.Core.MediaCover;
using Scholarr.Core.MediaFiles;
using Scholarr.Core.MediaFiles.Events;
using Scholarr.Core.Messaging.Events;
using Scholarr.Core.ResearcherStats;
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
        IHandle<WorkGrabbedEvent>,
        IHandle<WorkEditedEvent>,
        IHandle<WorkUpdatedEvent>,
        IHandle<WorkDeletedEvent>,
        IHandle<WorkImportedEvent>,
        IHandle<TrackImportedEvent>,
        IHandle<WorkFileDeletedEvent>,
        IHandle<PaperFigureUpdatedEvent>
    {
        protected readonly IResearcherService _researcherService;
        protected readonly IWorkVersionService _workVersionService;
        protected readonly IAddWorkService _addWorkService;
        private readonly IHandOverSharedWorks _handOverSharedWorks;
        private readonly IMergedWorks _mergedWorks;
        private readonly IPaperFigureService _paperFigureService;

        public BookController(IResearcherService researcherService,
                          IWorkService workService,
                          IAddWorkService addWorkService,
                          IWorkVersionService workVersionService,
                          IHandOverSharedWorks handOverSharedWorks,
                          IMergedWorks mergedWorks,
                          IPaperFigureService paperFigureService,
                          ICollectionWorkLinkService collectionWorkLinkService,
                          IResearcherStatisticsService researcherStatisticsService,
                          IMapCoversToLocal coverMapper,
                          IUpgradableSpecification upgradableSpecification,
                          IBroadcastSignalRMessage signalRBroadcaster,
                          QualityProfileExistsValidator qualityProfileExistsValidator,
                          MetadataProfileExistsValidator metadataProfileExistsValidator)

        : base(workService, collectionWorkLinkService, researcherStatisticsService, coverMapper, upgradableSpecification, signalRBroadcaster)
        {
            _researcherService = researcherService;
            _workVersionService = workVersionService;
            _addWorkService = addWorkService;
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
                var workVersionTask = Task.Run(() => _workVersionService.GetAllMonitoredWorkVersions());
                var metadataTask = Task.Run(() => _researcherService.GetAllResearchers());
                var works = _workService.GetAllWorks();

                var versionsByWork = workVersionTask.GetAwaiter().GetResult().GroupBy(x => x.WorkId).ToDictionary(x => x.Key, y => y.ToList());

                var researchers = metadataTask.GetAwaiter().GetResult().ToDictionary(x => x.ResearcherMetadataId);

                foreach (var work in works)
                {
                    work.Researcher = researchers[work.ResearcherMetadataId];
                    if (versionsByWork.TryGetValue(work.Id, out var workVersions))
                    {
                        work.Versions = workVersions;
                    }
                    else
                    {
                        work.Versions = new List<WorkVersion>();
                    }
                }

                return MapToResource(works, false);
            }

            if (authorId.HasValue)
            {
                var works = _workService.GetLinkedWorks(authorId.Value);

                var researchers = works.Select(x => x.ResearcherMetadataId)
                    .Distinct()
                    .ToDictionary(x => x, x => _researcherService.GetResearcherByMetadataId(x));
                var versionsByWork = _workVersionService.GetWorkVersionsByWork(works.Select(x => x.Id).ToList())
                    .GroupBy(x => x.WorkId)
                    .ToDictionary(x => x.Key, y => y.ToList());

                foreach (var work in works)
                {
                    work.Researcher = researchers[work.ResearcherMetadataId];
                    if (versionsByWork.TryGetValue(work.Id, out var workVersions))
                    {
                        work.Versions = workVersions;
                    }
                    else
                    {
                        work.Versions = new List<WorkVersion>();
                    }
                }

                return MapToResource(works, false);
            }

            if (titleSlug.IsNotNullOrWhiteSpace())
            {
                var work = _workService.FindBySlug(titleSlug);

                if (work == null)
                {
                    return MapToResource(new List<Work>(), false);
                }

                if (includeAllAuthorBooks)
                {
                    return MapToResource(_workService.GetWorksByResearcher(work.ResearcherId), false);
                }
                else
                {
                    return MapToResource(new List<Work> { work }, false);
                }
            }

            return MapToResource(_workService.GetWorks(bookIds), false);
        }

        [HttpGet("{id:int}/overview")]
        public object Overview(int id)
        {
            var overview = _workVersionService.GetWorkVersionsByWork(id).ShownOverview();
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
                Selected = _workService.GetWork(id).Figure ?? 1,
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
            var work = _addWorkService.AddWork(bookResource.ToModel());

            return Created(work.Id);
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

            var work = _workService.GetWork(bookResource.Id);

            var model = bookResource.ToModel(work);

            _workService.UpdateWork(model);
            _workVersionService.UpdateMany(model.Versions.Value);

            BroadcastResourceChange(ModelAction.Updated, model.Id);

            return Accepted(model.Id);
        }

        [RestDeleteById]
        public void DeleteBook(int id, bool deleteFiles = false, bool addImportListExclusion = false)
        {
            _workService.DeleteWork(id, deleteFiles, addImportListExclusion);
        }

        [HttpPut("monitor")]
        public IActionResult SetBooksMonitored([FromBody]BooksMonitoredResource resource)
        {
            _workService.SetMonitored(resource.BookIds, resource.Monitored);

            if (resource.BookIds.Count == 1)
            {
                _workService.SetWorkMonitored(resource.BookIds.First(), resource.Monitored);
            }
            else
            {
                _workService.SetMonitored(resource.BookIds, resource.Monitored);
            }

            return Accepted(MapToResource(_workService.GetWorks(resource.BookIds), false));
        }

        [NonAction]
        public void Handle(WorkGrabbedEvent message)
        {
            foreach (var work in message.Work.Works)
            {
                var resource = work.ToResource();
                resource.Grabbed = true;

                BroadcastResourceChange(ModelAction.Updated, resource);
            }
        }

        protected override BookResource MapToResource(Work book, bool includeAuthor)
        {
            var resource = base.MapToResource(book, includeAuthor);
            AddMergedPreprints(new List<BookResource> { resource });

            return resource;
        }

        protected override List<BookResource> MapToResource(List<Work> books, bool includeAuthor)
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
                .Select(m => new MergedPreprintResource { ForeignBookId = m.ForeignWorkId, Title = m.Title, ReleaseDate = m.ReleaseDate })
                .ToList());
        }

        [NonAction]
        public void Handle(WorkEditedEvent message)
        {
            BroadcastResourceChange(ModelAction.Updated, MapToResource(message.Work, true));
        }

        [NonAction]
        public void Handle(WorkUpdatedEvent message)
        {
            BroadcastResourceChange(ModelAction.Updated, MapToResource(message.Work, true));
        }

        [NonAction]
        public void Handle(WorkDeletedEvent message)
        {
            BroadcastResourceChange(ModelAction.Deleted, message.Work.ToResource());
        }

        [NonAction]
        public void Handle(WorkImportedEvent message)
        {
            BroadcastResourceChange(ModelAction.Updated, MapToResource(message.Work, true));
        }

        [NonAction]
        public void Handle(TrackImportedEvent message)
        {
            BroadcastResourceChange(ModelAction.Updated, message.WorkInfo.Work.ToResource());
        }

        [NonAction]
        public void Handle(WorkFileDeletedEvent message)
        {
            if (message.Reason == DeleteMediaFileReason.Upgrade)
            {
                return;
            }

            BroadcastResourceChange(ModelAction.Updated, MapToResource(message.WorkFile.WorkVersion.Value.Work.Value, true));
        }

        [NonAction]
        public void Handle(PaperFigureUpdatedEvent message)
        {
            var resource = MapToResource(message.Work, true);

            // Empty values are left out of messages, so an open page would keep the old figure
            resource.FigureUrl ??= string.Empty;

            BroadcastResourceChange(ModelAction.Updated, resource);
        }
    }
}
