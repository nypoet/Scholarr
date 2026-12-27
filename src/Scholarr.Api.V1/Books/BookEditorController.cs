using Microsoft.AspNetCore.Mvc;
using Scholarr.Core.Books;
using Scholarr.Core.Messaging.Commands;
using Scholarr.Http;

namespace Scholarr.Api.V1.Books
{
    [V1ApiController("book/editor")]
    [V1ApiController("work/editor")]
    public class BookEditorController : Controller
    {
        private readonly IWorkService _workService;
        private readonly IManageCommandQueue _commandQueueManager;

        public BookEditorController(IWorkService workService, IManageCommandQueue commandQueueManager)
        {
            _workService = workService;
            _commandQueueManager = commandQueueManager;
        }

        [HttpPut]
        public IActionResult SaveAll([FromBody] BookEditorResource resource)
        {
            var worksToUpdate = _workService.GetWorks(resource.BookIds);

            foreach (var work in worksToUpdate)
            {
                if (resource.Monitored.HasValue)
                {
                    work.Monitored = resource.Monitored.Value;
                }
            }

            _workService.UpdateMany(worksToUpdate);
            return Accepted(worksToUpdate.ToResource());
        }

        [HttpDelete]
        public void DeleteBook([FromBody] BookEditorResource resource)
        {
            foreach (var workId in resource.BookIds)
            {
                _workService.DeleteWork(workId, resource.DeleteFiles ?? false, resource.AddImportListExclusion ?? false);
            }
        }
    }
}
