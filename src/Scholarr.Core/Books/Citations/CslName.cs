using System;
using System.Linq;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Scholarr.Common.Extensions;

namespace Scholarr.Core.Books.Citations
{
    // A name in CSL-JSON: family and given for a person, literal for a group or a single word
    public class CslName
    {
        private static readonly Regex Group = new (@"\b(collaboration|consortium|group|team|committee|network|society|association|institute|university)\b", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex Suffixes = new (@"^(jr|sr|ii|iii|iv)\.?$", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        [JsonPropertyName("family")]
        public string Family { get; set; }

        [JsonPropertyName("given")]
        public string Given { get; set; }

        [JsonPropertyName("suffix")]
        public string Suffix { get; set; }

        [JsonPropertyName("literal")]
        public string Literal { get; set; }

        public static CslName From(string name)
        {
            name = name.CleanSpaces();

            // OpenAlex has a few names as "Haziza, David", and "Horner, David, Dave" with a nickname
            var parts = name.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            if (Group.IsMatch(name) || parts.Length == 0)
            {
                return new CslName { Literal = name };
            }

            if (parts.Length > 1 && !Suffixes.IsMatch(parts[1]))
            {
                return new CslName { Family = parts[0], Given = parts[1], Suffix = parts.Skip(2).FirstOrDefault(p => Suffixes.IsMatch(p)) };
            }

            var words = string.Join(" ", parts).Split(' ').ToList();
            string suffix = null;

            if (words.Count > 2 && Suffixes.IsMatch(words[^1]))
            {
                suffix = words[^1];
                words.RemoveAt(words.Count - 1);
            }

            if (words.Count < 2)
            {
                return new CslName { Literal = name };
            }

            // Small words before the last name belong to it: "Ludwig van der Berg", "Rolando de Santiago"
            var family = words.Count - 1;

            while (family > 1 && char.IsLower(words[family - 1][0]))
            {
                family--;
            }

            return new CslName
            {
                Family = string.Join(" ", words.Skip(family)),
                Given = string.Join(" ", words.Take(family)),
                Suffix = suffix
            };
        }
    }
}
