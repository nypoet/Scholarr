using System.Collections.Generic;
using System.Linq;
using Microsoft.AspNetCore.Mvc;
using Scholarr.Core.MediaFiles.PdfDetails;
using Scholarr.Http;

namespace Scholarr.Api.V1.Books
{
    // What writing details into PDFs would change (#153); the command WritePdfDetails writes them
    [V1ApiController("book/pdfdetails")]
    [V1ApiController("work/pdfdetails")]
    public class PdfDetailsController : Controller
    {
        private readonly IPdfDetailsService _pdfDetailsService;

        public PdfDetailsController(IPdfDetailsService pdfDetailsService)
        {
            _pdfDetailsService = pdfDetailsService;
        }

        [HttpPost("preview")]
        [Consumes("application/json")]
        [Produces("application/json")]
        public List<PdfDetailsPreviewResource> Preview([FromBody] PdfDetailsPreviewRequest request)
        {
            var bookIds = request.BookIds ?? new List<int>();
            var previews = request.Remove ? _pdfDetailsService.PreviewRemoval(bookIds) : _pdfDetailsService.Preview(bookIds, request.FillGapsOnly);

            return previews.Select(p => new PdfDetailsPreviewResource
            {
                BookId = p.WorkId,
                BookFileId = p.WorkFileId,
                Path = p.Path,
                Changes = p.Changes,
                Skipped = p.Skipped
            }).ToList();
        }
    }

    public class PdfDetailsPreviewRequest
    {
        public List<int> BookIds { get; set; }
        public bool FillGapsOnly { get; set; }

        // Shows what taking Scholarr's details out again would change (the command RemovePdfDetails)
        public bool Remove { get; set; }
    }

    public class PdfDetailsPreviewResource
    {
        public int BookId { get; set; }
        public int BookFileId { get; set; }
        public string Path { get; set; }
        public List<PdfDetailChange> Changes { get; set; }
        public string Skipped { get; set; }
    }
}
