using System;
using System.Collections.Generic;
using Scholarr.Api.V1.Author;
using Scholarr.Api.V1.CustomFormats;
using Scholarr.Core.CustomFormats;
using Scholarr.Core.Indexers;
using Scholarr.Core.Qualities;
using Scholarr.Http.REST;

namespace Scholarr.Api.V1.Blocklist
{
    public class BlocklistResource : RestResource
    {
        public int AuthorId { get; set; }
        public List<int> BookIds { get; set; }
        public string SourceTitle { get; set; }
        public QualityModel Quality { get; set; }
        public List<CustomFormatResource> CustomFormats { get; set; }
        public DateTime Date { get; set; }
        public DownloadProtocol Protocol { get; set; }
        public string Indexer { get; set; }
        public string Message { get; set; }

        public AuthorResource Author { get; set; }
    }

    public static class BlocklistResourceMapper
    {
        public static BlocklistResource MapToResource(this Scholarr.Core.Blocklisting.Blocklist model, ICustomFormatCalculationService formatCalculator)
        {
            if (model == null)
            {
                return null;
            }

            return new BlocklistResource
            {
                Id = model.Id,

                AuthorId = model.ResearcherId,
                BookIds = model.WorkIds,
                SourceTitle = model.SourceTitle,
                Quality = model.Quality,
                CustomFormats = formatCalculator.ParseCustomFormat(model, model.Researcher).ToResource(false),
                Date = model.Date,
                Protocol = model.Protocol,
                Indexer = model.Indexer,
                Message = model.Message,

                Author = model.Researcher.ToResource()
            };
        }
    }
}
