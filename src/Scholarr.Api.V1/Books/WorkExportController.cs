using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc;
using Scholarr.Core.Books.Citations;
using Scholarr.Http;

namespace Scholarr.Api.V1.Books
{
    // Works as CSL-JSON, for citation tools (#53)
    [V1ApiController("book/export")]
    [V1ApiController("work/export")]
    public class WorkExportController : Controller
    {
        private readonly ICitationExportService _citationExportService;

        public WorkExportController(ICitationExportService citationExportService)
        {
            _citationExportService = citationExportService;
        }

        [HttpGet]
        [Produces(CslItem.MediaType)]
        public List<CslItem> ExportWorks([FromQuery] List<int> bookIds)
        {
            return _citationExportService.Export(bookIds);
        }

        // For more works than fit in an address
        [HttpPost]
        [Consumes("application/json")]
        [Produces(CslItem.MediaType)]
        public List<CslItem> ExportWorks([FromBody] WorkExportResource resource)
        {
            return _citationExportService.Export(resource.BookIds);
        }
    }

    public class WorkExportResource
    {
        public List<int> BookIds { get; set; }
    }
}
