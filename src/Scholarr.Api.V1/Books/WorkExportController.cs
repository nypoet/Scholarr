using System.Collections.Generic;
using System.Text;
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

        // The same as BibTeX, for LaTeX (#151)
        [HttpGet("bibtex")]
        [Produces(BibtexWriter.MediaType)]
        [ProducesResponseType(typeof(string), 200)]
        public ContentResult ExportBibtex([FromQuery] List<int> bookIds)
        {
            return Content(BibtexWriter.Write(_citationExportService.Export(bookIds)), BibtexWriter.MediaType, Encoding.UTF8);
        }

        [HttpPost("bibtex")]
        [Consumes("application/json")]
        [Produces(BibtexWriter.MediaType)]
        [ProducesResponseType(typeof(string), 200)]
        public ContentResult ExportBibtex([FromBody] WorkExportResource resource)
        {
            return ExportBibtex(resource.BookIds);
        }
    }

    public class WorkExportResource
    {
        public List<int> BookIds { get; set; }
    }
}
