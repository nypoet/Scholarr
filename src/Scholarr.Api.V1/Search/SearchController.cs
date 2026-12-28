using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.AspNetCore.Mvc;
using Scholarr.Api.V1.Author;
using Scholarr.Api.V1.Books;
using Scholarr.Core.Books;
using Scholarr.Core.MediaCover;
using Scholarr.Core.MetadataSource;
using Scholarr.Core.Organizer;
using Scholarr.Http;

namespace Scholarr.Api.V1.Search
{
    [V1ApiController]
    public class SearchController : Controller
    {
        private readonly ISearchForNewEntity _searchProxy;
        private readonly IBuildFileNames _fileNameBuilder;
        private readonly IMapCoversToLocal _coverMapper;

        public SearchController(ISearchForNewEntity searchProxy, IBuildFileNames fileNameBuilder, IMapCoversToLocal coverMapper)
        {
            _searchProxy = searchProxy;
            _fileNameBuilder = fileNameBuilder;
            _coverMapper = coverMapper;
        }

        [HttpGet]
        public object Search([FromQuery] string term)
        {
            var searchResults = _searchProxy.SearchForNewEntity(term);
            return MapToResource(searchResults).ToList();
        }

        private IEnumerable<SearchResource> MapToResource(IEnumerable<object> results)
        {
            var id = 1;
            foreach (var result in results)
            {
                var resource = new SearchResource();
                resource.Id = id++;

                if (result is Scholarr.Core.Books.Researcher researcher)
                {
                    resource.Author = researcher.ToResource();
                    resource.ForeignId = researcher.ForeignResearcherId;

                    _coverMapper.ConvertToLocalUrls(resource.Author.Id, MediaCoverEntity.Researcher, resource.Author.Images);

                    var poster = resource.Author.Images.FirstOrDefault(c => c.CoverType == MediaCoverTypes.Poster);

                    if (poster != null)
                    {
                        resource.Author.RemotePoster = poster.RemoteUrl;
                    }

                    resource.Author.Folder = _fileNameBuilder.GetResearcherFolder(researcher);
                }
                else if (result is Scholarr.Core.Books.Work work)
                {
                    resource.Book = work.ToResource();
                    resource.Book.Overview = work.Versions.Value.ShownOverview();
                    resource.Book.Author = work.Researcher.Value.ToResource();
                    resource.Book.Editions = work.Versions.Value.ToResource();
                    resource.ForeignId = work.ForeignWorkId;

                    _coverMapper.ConvertToLocalUrls(resource.Book.Id, MediaCoverEntity.Work, resource.Book.Images);
                    resource.Book.FigureUrl = _coverMapper.GetFigureUrl(resource.Book.Id);

                    var cover = resource.Book.Images.FirstOrDefault(c => c.CoverType == MediaCoverTypes.Cover);

                    if (cover != null)
                    {
                        resource.Book.RemoteCover = cover.RemoteUrl;
                    }

                    resource.Book.Author.Folder = _fileNameBuilder.GetResearcherFolder(work.Researcher);
                }
                else
                {
                    throw new NotImplementedException("Bad response from search all proxy");
                }

                yield return resource;
            }
        }
    }
}
