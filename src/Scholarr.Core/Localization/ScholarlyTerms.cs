using System.Text.RegularExpressions;

namespace Scholarr.Core.Localization
{
    // Task and command names are made from class names ("RefreshResearcherCommand" -> "Refresh Researcher").
    // What users read says Researcher, Work, Version and Collection, also for a name that still has an old word.
    public static class ScholarlyTerms
    {
        private static readonly Regex OldTerm = new (@"\b(Author|Book|Edition|Series)(s?)\b", RegexOptions.Compiled);

        public static string ForDisplay(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return text;
            }

            return OldTerm.Replace(text, m =>
            {
                var term = m.Groups[1].Value switch
                {
                    "Author" => "Researcher",
                    "Book" => "Work",
                    "Edition" => "Version",
                    _ => "Collection"
                };

                // "Series" is its own plural
                return m.Groups[1].Value == "Series" ? term : term + m.Groups[2].Value;
            });
        }
    }
}
