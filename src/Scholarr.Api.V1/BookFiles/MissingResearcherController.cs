using System.Collections.Generic;
using System.Linq;
using Microsoft.AspNetCore.Mvc;
using Scholarr.Core.MediaFiles.WorkImport;
using Scholarr.Http;

namespace Scholarr.Api.V1.BookFiles
{
    // What the last FindMissingResearchers command found
    [V1ApiController]
    public class MissingResearcherController : Controller
    {
        private readonly ISharedAuthorService _sharedAuthorService;

        public MissingResearcherController(ISharedAuthorService sharedAuthorService)
        {
            _sharedAuthorService = sharedAuthorService;
        }

        [HttpGet]
        [Produces("application/json")]
        public MissingResearchersResource GetMissingResearchers()
        {
            var found = _sharedAuthorService.LastPreview;

            return new MissingResearchersResource
            {
                Items = found.Researchers.Select(r => new MissingResearcherResource
                {
                    ForeignAuthorId = r.ForeignResearcherId,
                    Name = r.Name,
                    InLibrary = r.InLibrary,
                    FileCount = r.FileCount,
                    Titles = r.Titles
                }).ToList(),
                KnownFiles = found.KnownFiles,
                LeftFiles = found.LeftFiles
            };
        }
    }

    public class MissingResearchersResource
    {
        public List<MissingResearcherResource> Items { get; set; }
        public int KnownFiles { get; set; }
        public int LeftFiles { get; set; }
    }

    public class MissingResearcherResource
    {
        public string ForeignAuthorId { get; set; }
        public string Name { get; set; }
        public bool InLibrary { get; set; }
        public int FileCount { get; set; }
        public List<string> Titles { get; set; }
    }
}
