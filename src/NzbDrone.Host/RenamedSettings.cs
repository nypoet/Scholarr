using System;
using System.Collections;
using System.Linq;
using NzbDrone.Common.Exceptions;

namespace NzbDrone.Host
{
    // Server settings given as environment variables used to start with "Readarr" (#109). They are only
    // read under their new names. Ignoring an old one would quietly start Scholarr with its defaults,
    // such as another port or no sign-in rule, so it refuses to start instead.
    public static class RenamedSettings
    {
        private const string OldName = "Readarr";
        private const string NewName = "Scholarr";

        // .NET accepts both separators
        private static readonly string[] Separators = { "__", ":" };

        public static void EnsureNoneAreSet(IDictionary environment)
        {
            var renamed = environment.Keys
                .Cast<string>()
                .Where(name => Separators.Any(s => name.StartsWith(OldName + s, StringComparison.OrdinalIgnoreCase)))
                .OrderBy(name => name, StringComparer.Ordinal)
                .Select(name => $"{name} is now {NewName}{name.Substring(OldName.Length)}")
                .ToList();

            if (renamed.Any())
            {
                // Names only: a value can be a password
                throw new ScholarrStartupException("Some environment variables have a new name. Rename them and start Scholarr again: {0}", string.Join(", ", renamed));
            }
        }
    }
}
