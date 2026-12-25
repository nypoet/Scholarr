using NzbDrone.Core.Datastore;

namespace NzbDrone.Core.Books
{
    // One author of a work as the paper lists them (#87). Most are not researchers in the library.
    public class WorkAuthor : ModelBase
    {
        public int BookId { get; set; }

        // 1 is the first author
        public int Position { get; set; }
        public string Name { get; set; }

        // Null when OpenAlex could not tell who the author is
        public string ForeignAuthorId { get; set; }
        public string Orcid { get; set; }

        // The researcher in the library, if there is one; looked up when read, not stored
        public int? AuthorId { get; set; }

        public bool SameAs(WorkAuthor other)
        {
            return Position == other.Position && Name == other.Name && ForeignAuthorId == other.ForeignAuthorId && Orcid == other.Orcid;
        }
    }
}
