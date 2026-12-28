using System.Collections.Generic;
using System.Linq;
using Microsoft.AspNetCore.Mvc;
using Scholarr.Common.Extensions;
using Scholarr.Core.Books;
using Scholarr.Core.Books.Commands;
using Scholarr.Core.Messaging.Commands;
using Scholarr.Http;

namespace Scholarr.Api.V1.Author
{
    [V1ApiController("author/editor")]
    [V1ApiController("researcher/editor")]
    public class AuthorEditorController : Controller
    {
        private readonly IResearcherService _researcherService;
        private readonly IManageCommandQueue _commandQueueManager;

        public AuthorEditorController(IResearcherService researcherService, IManageCommandQueue commandQueueManager)
        {
            _researcherService = researcherService;
            _commandQueueManager = commandQueueManager;
        }

        [HttpPut]
        public IActionResult SaveAll([FromBody] AuthorEditorResource resource)
        {
            var researchersToUpdate = _researcherService.GetResearchers(resource.AuthorIds);
            var researchersToMove = new List<BulkMoveResearcher>();

            foreach (var researcher in researchersToUpdate)
            {
                if (resource.Monitored.HasValue)
                {
                    researcher.Monitored = resource.Monitored.Value;
                }

                if (resource.MonitorNewItems.HasValue)
                {
                    researcher.MonitorNewItems = resource.MonitorNewItems.Value;
                }

                if (resource.QualityProfileId.HasValue)
                {
                    researcher.QualityProfileId = resource.QualityProfileId.Value;
                }

                if (resource.MetadataProfileId.HasValue)
                {
                    researcher.MetadataProfileId = resource.MetadataProfileId.Value;
                }

                if (resource.RootFolderPath.IsNotNullOrWhiteSpace())
                {
                    researcher.RootFolderPath = resource.RootFolderPath;
                    researchersToMove.Add(new BulkMoveResearcher
                    {
                        ResearcherId = researcher.Id,
                        SourcePath = researcher.Path
                    });
                }

                if (resource.Tags != null)
                {
                    var newTags = resource.Tags;
                    var applyTags = resource.ApplyTags;

                    switch (applyTags)
                    {
                        case ApplyTags.Add:
                            newTags.ForEach(t => researcher.Tags.Add(t));
                            break;
                        case ApplyTags.Remove:
                            newTags.ForEach(t => researcher.Tags.Remove(t));
                            break;
                        case ApplyTags.Replace:
                            researcher.Tags = new HashSet<int>(newTags);
                            break;
                    }
                }
            }

            if (resource.MoveFiles && researchersToMove.Any())
            {
                _commandQueueManager.Push(new BulkMoveResearcherCommand
                {
                    DestinationRootFolder = resource.RootFolderPath,
                    Researcher = researchersToMove
                });
            }

            return Accepted(_researcherService.UpdateResearchers(researchersToUpdate, !resource.MoveFiles).ToResource());
        }

        [HttpDelete]
        public object DeleteAuthor([FromBody] AuthorEditorResource resource)
        {
            foreach (var researcherId in resource.AuthorIds)
            {
                _researcherService.DeleteResearcher(researcherId, resource.DeleteFiles);
            }

            return new { };
        }
    }
}
