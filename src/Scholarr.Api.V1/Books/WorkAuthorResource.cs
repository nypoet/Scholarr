using System.Collections.Generic;
using System.Linq;
using Scholarr.Core.Books;

namespace Scholarr.Api.V1.Books
{
    // One author of a work, in the paper's order (#87)
    public class WorkAuthorResource
    {
        public int Position { get; set; }
        public string Name { get; set; }
        public string LastName { get; set; }
        public string ForeignAuthorId { get; set; }
        public string Orcid { get; set; }

        // The researcher's ID when they are in the library
        public int? AuthorId { get; set; }
    }

    public static class WorkAuthorResourceMapper
    {
        public static List<WorkAuthorResource> ToResource(this IEnumerable<WorkAuthor> models)
        {
            return (models ?? Enumerable.Empty<WorkAuthor>()).Select(m => new WorkAuthorResource
            {
                Position = m.Position,
                Name = m.Name,
                LastName = WorkFields.LastName(m.Name),
                ForeignAuthorId = m.ForeignResearcherId,
                Orcid = m.Orcid,
                AuthorId = m.ResearcherId
            }).ToList();
        }
    }
}
