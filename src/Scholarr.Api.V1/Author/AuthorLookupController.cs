using System.Collections.Generic;
using System.Linq;
using Microsoft.AspNetCore.Mvc;
using Scholarr.Core.MediaCover;
using Scholarr.Core.MetadataSource;
using Scholarr.Core.Organizer;
using Scholarr.Http;

namespace Scholarr.Api.V1.Author
{
    [V1ApiController("author/lookup")]
    [V1ApiController("researcher/lookup")]
    public class AuthorLookupController : Controller
    {
        private readonly ISearchForNewResearcher _searchProxy;
        private readonly IBuildFileNames _fileNameBuilder;
        private readonly IMapCoversToLocal _coverMapper;

        public AuthorLookupController(ISearchForNewResearcher searchProxy, IBuildFileNames fileNameBuilder, IMapCoversToLocal coverMapper)
        {
            _searchProxy = searchProxy;
            _fileNameBuilder = fileNameBuilder;
            _coverMapper = coverMapper;
        }

        [HttpGet]
        public object Search([FromQuery] string term)
        {
            var searchResults = _searchProxy.SearchForNewResearcher(term);
            return MapToResource(searchResults).ToList();
        }

        private IEnumerable<AuthorResource> MapToResource(IEnumerable<Scholarr.Core.Books.Researcher> researcher)
        {
            foreach (var currentResearcher in researcher)
            {
                var resource = currentResearcher.ToResource();

                _coverMapper.ConvertToLocalUrls(resource.Id, MediaCoverEntity.Researcher, resource.Images);

                var poster = resource.Images.FirstOrDefault(c => c.CoverType == MediaCoverTypes.Poster);

                if (poster != null)
                {
                    resource.RemotePoster = poster.RemoteUrl;
                }

                resource.Folder = _fileNameBuilder.GetResearcherFolder(currentResearcher);

                yield return resource;
            }
        }
    }
}
