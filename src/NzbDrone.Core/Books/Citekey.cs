using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using NzbDrone.Common.Extensions;

namespace NzbDrone.Core.Books
{
    // Citation keys in the style of Better BibTeX's default, auth.lower + shorttitle(3,3) + year (#89):
    // "griggsHealthcareBlockchainSystem2018"
    public static class Citekey
    {
        private const int TitleWords = 3;

        private static readonly Regex Markup = new (@"<[^>]+>|\$\$.*?\$\$|\$[^$]*\$|\\\(.*?\\\)", RegexOptions.Compiled);

        // Hyphens and apostrophes join a word: "Pre-training" is "Pretraining"
        private static readonly Regex Joiners = new (@"[\p{Pd}'’‘]", RegexOptions.Compiled);
        private static readonly Regex Separators = new (@"[^\p{L}\p{M}\p{N}]+", RegexOptions.Compiled);

        // Articles, prepositions and conjunctions
        private static readonly HashSet<string> SkipWords = new (StringComparer.OrdinalIgnoreCase)
        {
            "a", "an", "the", "about", "above", "across", "after", "against", "along", "among", "and", "around", "as", "at",
            "before", "behind", "below", "beneath", "beside", "besides", "between", "beyond", "but", "by", "despite", "down",
            "during", "except", "for", "from", "in", "inside", "into", "near", "nor", "of", "off", "on", "onto", "or", "over",
            "past", "per", "since", "so", "than", "through", "to", "toward", "towards", "under", "until", "up", "upon", "via",
            "with", "within", "without", "yet"
        };

        // Letters that are not a plain letter plus an accent
        private static readonly Dictionary<char, string> Letters = new ()
        {
            { 'ß', "ss" }, { 'æ', "ae" }, { 'Æ', "AE" }, { 'œ', "oe" }, { 'Œ', "OE" }, { 'ø', "o" }, { 'Ø', "O" },
            { 'ł', "l" }, { 'Ł', "L" }, { 'đ', "d" }, { 'Đ', "D" }, { 'ð', "d" }, { 'þ', "th" }, { 'ı', "i" }
        };

        public static string For(string firstAuthorLastName, string title, int? year)
        {
            var words = Separators.Split(Joiners.Replace(Markup.Replace(title ?? string.Empty, " "), string.Empty))
                .Where(w => !SkipWords.Contains(w))
                .Select(Ascii)
                .Where(w => w.Length > 0)
                .Take(TitleWords)
                .Select(w => char.ToUpperInvariant(w[0]) + w.Substring(1));

            return Ascii(firstAuthorLastName).ToLowerInvariant() + string.Concat(words) + year;
        }

        // The key itself, or with the first free letter: a, b ... z, aa, ab ...
        public static string Unique(string key, ICollection<string> taken)
        {
            var candidate = key;

            for (var n = 1; taken.Contains(candidate); n++)
            {
                candidate = key + Suffix(n);
            }

            return candidate;
        }

        private static string Suffix(int n)
        {
            var suffix = string.Empty;

            for (; n > 0; n = (n - 1) / 26)
            {
                suffix = (char)('a' + ((n - 1) % 26)) + suffix;
            }

            return suffix;
        }

        private static string Ascii(string text)
        {
            var result = new StringBuilder();

            foreach (var c in (text ?? string.Empty).RemoveAccent())
            {
                if (Letters.TryGetValue(c, out var letters))
                {
                    result.Append(letters);
                }
                else if (c < 128 && char.IsLetterOrDigit(c))
                {
                    result.Append(c);
                }
            }

            return result.ToString();
        }
    }
}
