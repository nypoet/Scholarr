using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc;
using Scholarr.Core.MediaFiles;
using Scholarr.Http;

namespace Scholarr.Api.V1.Books
{
    [V1ApiController("rename")]
    public class RenameBookController : Controller
    {
        private readonly IRenameWorkFileService _renameWorkFileService;

        public RenameBookController(IRenameWorkFileService renameWorkFileService)
        {
            _renameWorkFileService = renameWorkFileService;
        }

        [HttpGet]
        public List<RenameBookResource> GetBookFiles(int authorId, int? bookId)
        {
            if (bookId.HasValue)
            {
                return _renameWorkFileService.GetRenamePreviews(authorId, bookId.Value).ToResource();
            }

            return _renameWorkFileService.GetRenamePreviews(authorId).ToResource();
        }
    }
}
