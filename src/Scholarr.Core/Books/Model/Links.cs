using Equ;
using Scholarr.Core.Datastore;

namespace Scholarr.Core.Books
{
    public class Links : MemberwiseEquatable<Links>, IEmbeddedDocument
    {
        public string Url { get; set; }
        public string Name { get; set; }
    }
}
