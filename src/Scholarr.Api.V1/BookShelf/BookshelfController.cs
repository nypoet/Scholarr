using System.Linq;
using Microsoft.AspNetCore.Mvc;
using Scholarr.Core.Books;
using Scholarr.Http;

namespace Scholarr.Api.V1.Bookshelf
{
    [V1ApiController]
    public class BookshelfController : Controller
    {
        private readonly IResearcherService _researcherService;
        private readonly IWorkMonitoredService _workMonitoredService;

        public BookshelfController(IResearcherService researcherService, IWorkMonitoredService workMonitoredService)
        {
            _researcherService = researcherService;
            _workMonitoredService = workMonitoredService;
        }

        [HttpPost]
        public IActionResult UpdateAll([FromBody] BookshelfResource request)
        {
            //Read from request
            var researcherToUpdate = _researcherService.GetResearchers(request.Authors.Select(s => s.Id));

            foreach (var s in request.Authors)
            {
                var researcher = researcherToUpdate.Single(c => c.Id == s.Id);

                if (s.Monitored.HasValue)
                {
                    researcher.Monitored = s.Monitored.Value;
                }

                if (request.MonitoringOptions != null && request.MonitoringOptions.Monitor == MonitorTypes.None)
                {
                    researcher.Monitored = false;
                }

                if (request.MonitorNewItems.HasValue)
                {
                    researcher.MonitorNewItems = request.MonitorNewItems.Value;
                }

                _workMonitoredService.SetWorkMonitoredStatus(researcher, request.MonitoringOptions);
            }

            return Accepted(request);
        }
    }
}
