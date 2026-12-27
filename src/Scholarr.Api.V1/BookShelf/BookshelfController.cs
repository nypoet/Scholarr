using System.Linq;
using Microsoft.AspNetCore.Mvc;
using Scholarr.Core.Books;
using Scholarr.Http;

namespace Scholarr.Api.V1.Bookshelf
{
    [V1ApiController]
    public class BookshelfController : Controller
    {
        private readonly IAuthorService _authorService;
        private readonly IWorkMonitoredService _workMonitoredService;

        public BookshelfController(IAuthorService authorService, IWorkMonitoredService workMonitoredService)
        {
            _authorService = authorService;
            _workMonitoredService = workMonitoredService;
        }

        [HttpPost]
        public IActionResult UpdateAll([FromBody] BookshelfResource request)
        {
            //Read from request
            var authorToUpdate = _authorService.GetAuthors(request.Authors.Select(s => s.Id));

            foreach (var s in request.Authors)
            {
                var author = authorToUpdate.Single(c => c.Id == s.Id);

                if (s.Monitored.HasValue)
                {
                    author.Monitored = s.Monitored.Value;
                }

                if (request.MonitoringOptions != null && request.MonitoringOptions.Monitor == MonitorTypes.None)
                {
                    author.Monitored = false;
                }

                if (request.MonitorNewItems.HasValue)
                {
                    author.MonitorNewItems = request.MonitorNewItems.Value;
                }

                _workMonitoredService.SetWorkMonitoredStatus(author, request.MonitoringOptions);
            }

            return Accepted(request);
        }
    }
}
