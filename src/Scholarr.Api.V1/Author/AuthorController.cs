using System.Collections.Generic;
using System.Linq;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Scholarr.Common.Extensions;
using Scholarr.Core.Books;
using Scholarr.Core.Books.Commands;
using Scholarr.Core.Books.Events;
using Scholarr.Core.Datastore.Events;
using Scholarr.Core.MediaCover;
using Scholarr.Core.MediaFiles;
using Scholarr.Core.MediaFiles.Events;
using Scholarr.Core.Messaging.Commands;
using Scholarr.Core.Messaging.Events;
using Scholarr.Core.ResearcherStats;
using Scholarr.Core.RootFolders;
using Scholarr.Core.Validation;
using Scholarr.Core.Validation.Paths;
using Scholarr.Http;
using Scholarr.Http.REST;
using Scholarr.Http.REST.Attributes;
using Scholarr.SignalR;

namespace Scholarr.Api.V1.Author
{
    [V1ApiController]
    [V1ApiController("researcher")]
    public class AuthorController : RestControllerWithSignalR<AuthorResource, Scholarr.Core.Books.Researcher>,
                                IHandle<WorkImportedEvent>,
                                IHandle<WorkEditedEvent>,
                                IHandle<WorkFileDeletedEvent>,
                                IHandle<ResearcherAddedEvent>,
                                IHandle<ResearcherUpdatedEvent>,
                                IHandle<ResearcherEditedEvent>,
                                IHandle<ResearcherDeletedEvent>,
                                IHandle<ResearcherRenamedEvent>,
                                IHandle<MediaCoversUpdatedEvent>
    {
        private readonly IResearcherService _researcherService;
        private readonly IWorkService _workService;
        private readonly IAddResearcherService _addResearcherService;
        private readonly IResearcherStatisticsService _researcherStatisticsService;
        private readonly IMapCoversToLocal _coverMapper;
        private readonly IManageCommandQueue _commandQueueManager;
        private readonly IRootFolderService _rootFolderService;

        public AuthorController(IBroadcastSignalRMessage signalRBroadcaster,
                            IResearcherService researcherService,
                            IWorkService workService,
                            IAddResearcherService addResearcherService,
                            IResearcherStatisticsService researcherStatisticsService,
                            IMapCoversToLocal coverMapper,
                            IManageCommandQueue commandQueueManager,
                            IRootFolderService rootFolderService,
                            RecycleBinValidator recycleBinValidator,
                            RootFolderValidator rootFolderValidator,
                            MappedNetworkDriveValidator mappedNetworkDriveValidator,
                            ResearcherPathValidator researcherPathValidator,
                            ResearcherExistsValidator researcherExistsValidator,
                            ResearcherAncestorValidator researcherAncestorValidator,
                            SystemFolderValidator systemFolderValidator,
                            QualityProfileExistsValidator qualityProfileExistsValidator,
                            MetadataProfileExistsValidator metadataProfileExistsValidator,
                            AuthorFolderAsRootFolderValidator researcherFolderAsRootFolderValidator)
            : base(signalRBroadcaster)
        {
            _researcherService = researcherService;
            _workService = workService;
            _addResearcherService = addResearcherService;
            _researcherStatisticsService = researcherStatisticsService;

            _coverMapper = coverMapper;
            _commandQueueManager = commandQueueManager;
            _rootFolderService = rootFolderService;

            Http.Validation.RuleBuilderExtensions.ValidId(SharedValidator.RuleFor(s => s.QualityProfileId));
            Http.Validation.RuleBuilderExtensions.ValidId(SharedValidator.RuleFor(s => s.MetadataProfileId));

            SharedValidator.RuleFor(s => s.Path)
                           .Cascade(CascadeMode.Stop)
                           .IsValidPath()
                           .SetValidator(rootFolderValidator)
                           .SetValidator(mappedNetworkDriveValidator)
                           .SetValidator(researcherPathValidator)
                           .SetValidator(researcherAncestorValidator)
                           .SetValidator(recycleBinValidator)
                           .SetValidator(systemFolderValidator)
                           .When(s => !s.Path.IsNullOrWhiteSpace());

            SharedValidator.RuleFor(s => s.QualityProfileId).SetValidator(qualityProfileExistsValidator);
            SharedValidator.RuleFor(s => s.MetadataProfileId).SetValidator(metadataProfileExistsValidator);

            PostValidator.RuleFor(s => s.Path).IsValidPath().When(s => s.RootFolderPath.IsNullOrWhiteSpace());
            PostValidator.RuleFor(s => s.RootFolderPath)
                         .IsValidPath()
                         .SetValidator(researcherFolderAsRootFolderValidator)
                         .When(s => s.Path.IsNullOrWhiteSpace());
            PostValidator.RuleFor(s => s.AuthorName).NotEmpty();
            PostValidator.RuleFor(s => s.ForeignAuthorId).NotEmpty().SetValidator(researcherExistsValidator);

            PutValidator.RuleFor(s => s.Path).IsValidPath();
        }

        protected override AuthorResource GetResourceById(int id)
        {
            var researcher = _researcherService.GetResearcher(id);
            return GetResearcherResource(researcher);
        }

        private AuthorResource GetResearcherResource(Scholarr.Core.Books.Researcher researcher)
        {
            if (researcher == null)
            {
                return null;
            }

            var resource = researcher.ToResource();
            MapCoversToLocal(resource);
            FetchAndLinkResearcherStatistics(resource);
            LinkNextPreviousWorks(resource);

            LinkRootFolderPath(resource);

            return resource;
        }

        [HttpGet]
        public List<AuthorResource> AllAuthors()
        {
            var researcherStats = _researcherStatisticsService.ResearcherStatistics();
            var researcherResources = _researcherService.GetAllResearchers().ToResource();

            MapCoversToLocal(researcherResources.ToArray());
            LinkNextPreviousWorks(researcherResources.ToArray());
            LinkResearcherStatistics(researcherResources, researcherStats.ToDictionary(x => x.ResearcherId));
            LinkRootFolderPath(researcherResources.ToArray());

            return researcherResources;
        }

        [RestPostById]
        public ActionResult<AuthorResource> AddAuthor(AuthorResource authorResource)
        {
            var researcher = _addResearcherService.AddResearcher(authorResource.ToModel());

            return Created(researcher.Id);
        }

        [RestPutById]
        public ActionResult<AuthorResource> UpdateAuthor(AuthorResource authorResource, bool moveFiles = false)
        {
            var researcher = _researcherService.GetResearcher(authorResource.Id);

            if (moveFiles)
            {
                var sourcePath = researcher.Path;
                var destinationPath = authorResource.Path;

                _commandQueueManager.Push(new MoveResearcherCommand
                {
                    ResearcherId = researcher.Id,
                    SourcePath = sourcePath,
                    DestinationPath = destinationPath,
                    Trigger = CommandTrigger.Manual
                });
            }

            var model = authorResource.ToModel(researcher);

            _researcherService.UpdateResearcher(model);

            BroadcastResourceChange(ModelAction.Updated, authorResource);

            return Accepted(authorResource.Id);
        }

        [RestDeleteById]
        public void DeleteAuthor(int id, bool deleteFiles = false, bool addImportListExclusion = false)
        {
            _researcherService.DeleteResearcher(id, deleteFiles, addImportListExclusion);
        }

        private void MapCoversToLocal(params AuthorResource[] researchers)
        {
            foreach (var researcherResource in researchers)
            {
                _coverMapper.ConvertToLocalUrls(researcherResource.Id, MediaCoverEntity.Researcher, researcherResource.Images);
            }
        }

        private void LinkNextPreviousWorks(params AuthorResource[] researchers)
        {
            var nextWorks = _workService.GetNextWorksByResearcherMetadataId(researchers.Select(x => x.AuthorMetadataId));
            var lastWorks = _workService.GetLastWorksByResearcherMetadataId(researchers.Select(x => x.AuthorMetadataId));

            foreach (var researcherResource in researchers)
            {
                researcherResource.NextBook = nextWorks.GetValueOrDefault(researcherResource.AuthorMetadataId);
                researcherResource.LastBook = lastWorks.GetValueOrDefault(researcherResource.AuthorMetadataId);
            }
        }

        private void FetchAndLinkResearcherStatistics(AuthorResource resource)
        {
            LinkResearcherStatistics(resource, _researcherStatisticsService.ResearcherStatistics(resource.Id));
        }

        private void LinkResearcherStatistics(List<AuthorResource> resources, Dictionary<int, ResearcherStatistics> researcherStatistics)
        {
            foreach (var researcher in resources)
            {
                if (researcherStatistics.TryGetValue(researcher.Id, out var stats))
                {
                    LinkResearcherStatistics(researcher, stats);
                }
            }
        }

        private void LinkResearcherStatistics(AuthorResource resource, ResearcherStatistics researcherStatistics)
        {
            resource.Statistics = researcherStatistics.ToResource();
        }

        private void LinkRootFolderPath(params AuthorResource[] researchers)
        {
            var rootFolders = _rootFolderService.All();

            foreach (var researcher in researchers)
            {
                researcher.RootFolderPath = _rootFolderService.GetBestRootFolderPath(researcher.Path, rootFolders);
            }
        }

        // A shared work changes the numbers of every researcher who wrote it (#90)
        private void BroadcastLinkedResearchers(Scholarr.Core.Books.Researcher home, Work work)
        {
            BroadcastResourceChange(ModelAction.Updated, GetResearcherResource(home));

            foreach (var id in _workService.GetLinkedResearcherIds(work.Id).Where(id => id != home.Id))
            {
                BroadcastResourceChange(ModelAction.Updated, GetResourceById(id));
            }
        }

        [NonAction]
        public void Handle(WorkImportedEvent message)
        {
            BroadcastLinkedResearchers(message.Researcher, message.Work);
        }

        [NonAction]
        public void Handle(WorkEditedEvent message)
        {
            BroadcastLinkedResearchers(message.Work.Researcher.Value, message.Work);
        }

        [NonAction]
        public void Handle(WorkFileDeletedEvent message)
        {
            if (message.Reason == DeleteMediaFileReason.Upgrade)
            {
                return;
            }

            BroadcastLinkedResearchers(message.WorkFile.Researcher.Value, message.WorkFile.WorkVersion.Value.Work.Value);
        }

        [NonAction]
        public void Handle(ResearcherAddedEvent message)
        {
            BroadcastResourceChange(ModelAction.Updated, GetResearcherResource(message.Researcher));
        }

        [NonAction]
        public void Handle(ResearcherUpdatedEvent message)
        {
            BroadcastResourceChange(ModelAction.Updated, GetResearcherResource(message.Researcher));
        }

        [NonAction]
        public void Handle(ResearcherEditedEvent message)
        {
            BroadcastResourceChange(ModelAction.Updated, GetResearcherResource(message.Researcher));
        }

        [NonAction]
        public void Handle(ResearcherDeletedEvent message)
        {
            BroadcastResourceChange(ModelAction.Deleted, message.Researcher.ToResource());
        }

        [NonAction]
        public void Handle(ResearcherRenamedEvent message)
        {
            BroadcastResourceChange(ModelAction.Updated, message.Researcher.Id);
        }

        [NonAction]
        public void Handle(MediaCoversUpdatedEvent message)
        {
            BroadcastResourceChange(ModelAction.Updated, GetResearcherResource(message.Researcher));
        }
    }
}
