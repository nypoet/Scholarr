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
        protected readonly ISeriesService _seriesService;

        public SeriesController(ISeriesService seriesService)
        {
            _seriesService = seriesService;
        }

        [HttpGet]
        public List<SeriesResource> GetSeries(int authorId)
        {
            return _seriesService.GetByResearcherId(authorId).ToResource();
        }
    }
}
