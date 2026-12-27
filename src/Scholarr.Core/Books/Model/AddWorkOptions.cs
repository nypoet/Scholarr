using Scholarr.Core.Datastore;

namespace Scholarr.Core.Books
{
    public class AddWorkOptions : IEmbeddedDocument
    {
        public AddWorkOptions()
        {
            // default in case not set in db
            AddType = WorkAddType.Automatic;
        }

        public WorkAddType AddType { get; set; }
        public bool SearchForNewBook { get; set; }
    }

    public enum WorkAddType
    {
        Automatic,
        Manual
    }
}
