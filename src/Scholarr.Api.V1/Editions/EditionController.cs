using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc;
using Scholarr.Api.V1.Books;
using Scholarr.Core.Books;
using Scholarr.Http;

namespace Scholarr.Api.V1.Editions
{
    [V1ApiController]
    [V1ApiController("version")]
    public class EditionController : Controller
    {
        private readonly IWorkVersionService _workVersionService;

        public EditionController(IWorkVersionService workVersionService)
        {
            _workVersionService = workVersionService;
        }

        [HttpGet]
        public List<EditionResource> GetEditions([FromQuery]List<int> bookId)
        {
            var workVersions = _workVersionService.GetWorkVersionsByWork(bookId);

            return workVersions.ToResource();
        }
    }
}
