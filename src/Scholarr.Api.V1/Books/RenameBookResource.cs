using System.Collections.Generic;
using System.Linq;
using Scholarr.Http.REST;

namespace Scholarr.Api.V1.Books
{
    public class RenameBookResource : RestResource
    {
        public int AuthorId { get; set; }
        public int BookId { get; set; }
        public int BookFileId { get; set; }
        public string ExistingPath { get; set; }
        public string NewPath { get; set; }
    }

    public static class RenameBookResourceMapper
    {
        public static RenameBookResource ToResource(this Scholarr.Core.MediaFiles.RenameWorkFilePreview model)
        {
            if (model == null)
            {
                return null;
            }

            return new RenameBookResource
            {
                AuthorId = model.ResearcherId,
                BookId = model.WorkId,
                BookFileId = model.WorkFileId,
                ExistingPath = model.ExistingPath,
                NewPath = model.NewPath
            };
        }

        public static List<RenameBookResource> ToResource(this IEnumerable<Scholarr.Core.MediaFiles.RenameWorkFilePreview> models)
        {
            return models.Select(ToResource).ToList();
        }
    }
}
