using System;
using System.Collections.Generic;
using System.Linq;

namespace Scholarr.Http
{
    // Readarr's routes, kept in /api/v1 beside the new ones (/researcher, /work, /version,
    // /collection, /workfile) and deprecated; /api/v2 only has the new ones (#46, #54)
    public static class DeprecatedRoutes
    {
        public static readonly IReadOnlyDictionary<string, string> Replacements = new Dictionary<string, string>
        {
            { "api/v1/author", "api/v1/researcher" },
            { "api/v1/book", "api/v1/work" },
            { "api/v1/edition", "api/v1/version" },
            { "api/v1/series", "api/v1/collection" },
            { "api/v1/bookfile", "api/v1/workfile" }
        };

        // Matches whole path segments: /api/v1/book/lookup is deprecated, /api/v1/bookshelf isn't
        public static bool IsDeprecated(string relativePath)
        {
            var path = (relativePath ?? string.Empty).TrimStart('/');

            return Replacements.Keys.Any(prefix =>
                path.Equals(prefix, StringComparison.OrdinalIgnoreCase) ||
                path.StartsWith(prefix + "/", StringComparison.OrdinalIgnoreCase));
        }
    }
}
