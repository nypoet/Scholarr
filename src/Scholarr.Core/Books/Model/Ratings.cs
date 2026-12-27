using Equ;
using Scholarr.Core.Datastore;

namespace Scholarr.Core.Books
{
    public class Ratings : MemberwiseEquatable<Ratings>, IEmbeddedDocument
    {
        public int Votes { get; set; }
        public decimal Value { get; set; }

        public double Popularity => (double)Value * Votes;
    }
}
