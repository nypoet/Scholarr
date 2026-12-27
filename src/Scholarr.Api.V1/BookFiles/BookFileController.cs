using System.Collections.Generic;
using System.IO;
using System.IO.Abstractions;
using System.Linq;
using Microsoft.AspNetCore.Mvc;
using Scholarr.Core.Books;
using Scholarr.Core.Datastore.Events;
using Scholarr.Core.DecisionEngine.Specifications;
using Scholarr.Core.Exceptions;
using Scholarr.Core.MediaFiles;
using Scholarr.Core.MediaFiles.Events;
using Scholarr.Core.Messaging.Events;
using Scholarr.Http;
using Scholarr.Http.REST;
using Scholarr.Http.REST.Attributes;
using Scholarr.SignalR;
using BadRequestException = Scholarr.Core.Exceptions.BadRequestException;
using HttpStatusCode = System.Net.HttpStatusCode;

namespace Scholarr.Api.V1.BookFiles
{
    [V1ApiController]
    [V1ApiController("workfile")]
    public class BookFileController : RestControllerWithSignalR<BookFileResource, WorkFile>,
                                 IHandle<WorkFileAddedEvent>,
                                 IHandle<WorkFileDeletedEvent>
    {
        private readonly IMediaFileService _mediaFileService;
        private readonly IDeleteMediaFiles _mediaFileDeletionService;
        private readonly IMetadataTagService _metadataTagService;
        private readonly IResearcherService _researcherService;
        private readonly IWorkService _workService;
        private readonly IUpgradableSpecification _upgradableSpecification;

        public BookFileController(IBroadcastSignalRMessage signalRBroadcaster,
                               IMediaFileService mediaFileService,
                               IDeleteMediaFiles mediaFileDeletionService,
                               IMetadataTagService metadataTagService,
                               IResearcherService researcherService,
                               IWorkService workService,
                               IUpgradableSpecification upgradableSpecification)
            : base(signalRBroadcaster)
        {
            _mediaFileService = mediaFileService;
            _mediaFileDeletionService = mediaFileDeletionService;
            _metadataTagService = metadataTagService;
            _researcherService = researcherService;
            _workService = workService;
            _upgradableSpecification = upgradableSpecification;
        }

        private BookFileResource MapToResource(WorkFile workFile)
        {
            if (workFile.VersionId > 0 && workFile.Researcher != null && workFile.Researcher.Value != null)
            {
                return workFile.ToResource(workFile.Researcher.Value, _upgradableSpecification);
            }
            else
            {
                return workFile.ToResource();
            }
        }

        protected override BookFileResource GetResourceById(int id)
        {
            var resource = MapToResource(_mediaFileService.Get(id));
            resource.AudioTags = _metadataTagService.ReadTags((FileInfoBase)new FileInfo(resource.Path));
            return resource;
        }

        [HttpGet]
        public List<BookFileResource> GetBookFiles(int? authorId, [FromQuery]List<int> bookFileIds, [FromQuery(Name="bookId")]List<int> bookIds, bool? unmapped)
        {
            if (!authorId.HasValue && !bookFileIds.Any() && !bookIds.Any() && !unmapped.HasValue)
            {
                throw new BadRequestException("authorId, bookId, bookFileIds or unmapped must be provided");
            }

            if (unmapped.HasValue && unmapped.Value)
            {
                var files = _mediaFileService.GetUnmappedFiles();
                return files.ConvertAll(f => MapToResource(f));
            }

            if (authorId.HasValue && !bookIds.Any())
            {
                return _mediaFileService.GetLinkedFiles(authorId.Value).ConvertAll(f => f.ToResource(f.Researcher.Value, _upgradableSpecification));
            }

            if (bookIds.Any())
            {
                var result = new List<BookFileResource>();
                foreach (var workId in bookIds)
                {
                    var work = _workService.GetWork(workId);
                    var workAuthor = _researcherService.GetResearcher(work.ResearcherId);
                    result.AddRange(_mediaFileService.GetFilesByWork(work.Id).ConvertAll(f => f.ToResource(workAuthor, _upgradableSpecification)));
                }

                return result;
            }
            else
            {
                // trackfiles will come back with the researcher already populated
                var workFiles = _mediaFileService.Get(bookFileIds);
                return workFiles.ConvertAll(e => MapToResource(e));
            }
        }

        [RestPutById]
        public ActionResult<BookFileResource> SetQuality(BookFileResource bookFileResource)
        {
            var workFile = _mediaFileService.Get(bookFileResource.Id);
            workFile.Quality = bookFileResource.Quality;
            _mediaFileService.Update(workFile);
            return Accepted(workFile.Id);
        }

        [HttpPut("editor")]
        public IActionResult SetQuality([FromBody] BookFileListResource resource)
        {
            var workFiles = _mediaFileService.Get(resource.BookFileIds);

            foreach (var workFile in workFiles)
            {
                if (resource.Quality != null)
                {
                    workFile.Quality = resource.Quality;
                }
            }

            _mediaFileService.Update(workFiles);

            return Accepted(workFiles.ConvertAll(f => f.ToResource(workFiles.First().Researcher.Value, _upgradableSpecification)));
        }

        [RestDeleteById]
        public void DeleteBookFile(int id)
        {
            var workFile = _mediaFileService.Get(id);

            if (workFile == null)
            {
                throw new ScholarrClientException(HttpStatusCode.NotFound, "Book file not found");
            }

            if (workFile.VersionId > 0 && workFile.Researcher != null && workFile.Researcher.Value != null)
            {
                _mediaFileDeletionService.DeleteTrackFile(workFile.Researcher.Value, workFile);
            }
            else
            {
                _mediaFileDeletionService.DeleteTrackFile(workFile, "Unmapped_Files");
            }
        }

        [HttpDelete("bulk")]
        public object DeleteTrackFiles([FromBody] BookFileListResource resource)
        {
            var workFiles = _mediaFileService.Get(resource.BookFileIds);

            foreach (var workFile in workFiles)
            {
                if (workFile.VersionId > 0 && workFile.Researcher != null && workFile.Researcher.Value != null)
                {
                    _mediaFileDeletionService.DeleteTrackFile(workFile.Researcher.Value, workFile);
                }
                else
                {
                    _mediaFileDeletionService.DeleteTrackFile(workFile, "Unmapped_Files");
                }
            }

            return new { };
        }

        [NonAction]
        public void Handle(WorkFileAddedEvent message)
        {
            BroadcastResourceChange(ModelAction.Updated, MapToResource(message.WorkFile));
        }

        [NonAction]
        public void Handle(WorkFileDeletedEvent message)
        {
            BroadcastResourceChange(ModelAction.Deleted, MapToResource(message.WorkFile));
        }
    }
}
