using System.Collections.Generic;
using System.Linq;
using Scholarr.Common.Extensions;

namespace Scholarr.Core.Books
{
    public static class WorkVersionExtensions
    {
        // The abstract to show for a work: the shown version's own, or else another version's (#126).
        // The work page does the same in paperAbstract.ts.
        public static string ShownOverview(this IEnumerable<WorkVersion> workVersions)
        {
            return workVersions.OrderByDescending(e => e.Monitored)
                .Select(e => e.Overview)
                .FirstOrDefault(o => o.IsNotNullOrWhiteSpace()) ?? string.Empty;
        }
    }
}
