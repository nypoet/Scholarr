using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc;
using Scholarr.Core.Books;
using Scholarr.Http;

namespace Scholarr.Api.V1.Series
{
    [V1ApiController]
    [V1ApiController("collection")]
    public class SeriesController : Controller
    {
        protected readonly ICollectionService _seriesService;

        public SeriesController(ICollectionService collectionService)
        {
            _seriesService = collectionService;
        }

        [HttpGet]
        public List<SeriesResource> GetSeries(int authorId)
        {
            return _seriesService.GetByResearcherId(authorId).ToResource();
        }
    }
}
