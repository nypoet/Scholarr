using System.Collections.Generic;
using System.Linq;
using Scholarr.Core.Books;
using Scholarr.Http.REST;

namespace Scholarr.Api.V1.Series
{
    public class SeriesBookLinkResource : RestResource
    {
        public string Position { get; set; }
        public int SeriesPosition { get; set; }
        public int SeriesId { get; set; }
        public int BookId { get; set; }
    }

    public static class SeriesBookLinkResourceMapper
    {
        public static SeriesBookLinkResource ToResource(this CollectionWorkLink model)
        {
            return new SeriesBookLinkResource
            {
                Id = model.Id,
                Position = model.Position,
                SeriesPosition = model.CollectionPosition,
                SeriesId = model.CollectionId,
                BookId = model.WorkId
            };
        }

        public static List<SeriesBookLinkResource> ToResource(this IEnumerable<CollectionWorkLink> models)
        {
            return models?.Select(ToResource).ToList();
        }
    }
}
