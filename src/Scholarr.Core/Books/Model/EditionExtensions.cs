using System.Collections.Generic;
using System.Linq;
using Scholarr.Common.Extensions;

namespace Scholarr.Core.Books
{
    public static class EditionExtensions
    {
        // The abstract to show for a work: the shown version's own, or else another version's (#126).
        // The work page does the same in paperAbstract.ts.
        public static string ShownOverview(this IEnumerable<Edition> editions)
        {
            return editions.OrderByDescending(e => e.Monitored)
                .Select(e => e.Overview)
                .FirstOrDefault(o => o.IsNotNullOrWhiteSpace()) ?? string.Empty;
        }
    }
}
