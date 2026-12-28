using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Scholarr.Common.Extensions;

namespace Scholarr.Core.Books.Citations
{
    // The same entries as the CSL-JSON file, for LaTeX (#151)
    public static class BibtexWriter
    {
        public const string MediaType = "application/x-bibtex";

        private static readonly Dictionary<string, string> Types = new ()
        {
            { "article-journal", "article" },
            { "review", "article" },
            { "review-book", "article" },
            { "paper-conference", "inproceedings" },
            { "chapter", "incollection" },
            { "book", "book" },
            { "thesis", "phdthesis" },
            { "report", "techreport" }
        };

        // Formulas and the tags CSL-JSON allows stay; everything else is text
        private static readonly Regex Parts = new (@"(?<math>\$\$[^$]+\$\$|\$[^$]+\$)|<(?<close>/)?(?<tag>i|b|sub|sup)>", RegexOptions.Compiled);
        private static readonly Regex Special = new (@"[\\{}&%#_$~^]", RegexOptions.Compiled);
        private static readonly Regex PageRange = new (@"\s*[-–—]+\s*", RegexOptions.Compiled);

        public static string Write(IEnumerable<CslItem> items)
        {
            return string.Join("\n", items.Select(Entry));
        }

        private static string Entry(CslItem item)
        {
            var type = Types.GetValueOrDefault(item.Type, "misc");
            var date = item.Issued?.DateParts?.FirstOrDefault();
            var fields = new List<(string Name, string Value)>
            {
                // The second braces keep the capitals, which many styles would change
                ("title", "{{" + Text(item.Title) + "}}"),
                ("author", item.Author == null ? null : "{" + string.Join(" and ", item.Author.Select(Name)) + "}"),
                ("year", Braced(date?[0].ToString(CultureInfo.InvariantCulture))),

                // LaTeX has its own names for months, written without braces
                ("month", date?.Count > 1 ? CultureInfo.InvariantCulture.DateTimeFormat.GetAbbreviatedMonthName(date[1]).ToLowerInvariant() : null),
                type is "inproceedings" or "incollection" ? ("booktitle", Braced(Braced(Text(item.ContainerTitle)))) : ("journal", Braced(Text(item.ContainerTitle))),
                (type switch { "phdthesis" => "school", "techreport" => "institution", _ => "publisher" }, Braced(Text(item.Publisher))),
                ("volume", Braced(Text(item.Volume))),
                ("number", Braced(Text(item.Issue))),
                ("pages", Braced(item.Page == null ? null : Text(PageRange.Replace(item.Page, "--")))),
                ("doi", Braced(item.Doi)),
                ("url", Braced(item.Url))
            };

            if (item.Note?.StartsWith("arXiv:") == true)
            {
                fields.Add(("eprint", Braced(item.Note.Substring("arXiv:".Length))));
                fields.Add(("archiveprefix", "{arXiv}"));
            }

            return $"@{type}{{{item.Id},\n" + string.Concat(fields.Where(f => f.Value != null).Select(f => $"  {f.Name} = {f.Value},\n")) + "}\n";
        }

        private static string Braced(string value)
        {
            return value.IsNullOrWhiteSpace() ? null : "{" + value + "}";
        }

        private static string Name(CslName name)
        {
            // Braces keep a group from being split into first and last names
            return name.Literal != null
                ? "{" + Text(name.Literal) + "}"
                : string.Join(", ", new[] { name.Family, name.Suffix, name.Given }.Where(p => p.IsNotNullOrWhiteSpace()).Select(Text));
        }

        private static string Text(string value)
        {
            if (value == null)
            {
                return null;
            }

            var result = new StringBuilder();
            var open = 0;
            var at = 0;

            foreach (Match match in Parts.Matches(value))
            {
                result.Append(Escape(value.Substring(at, match.Index - at)));
                at = match.Index + match.Length;

                if (match.Groups["math"].Success)
                {
                    result.Append('$').Append(match.Value.Trim('$')).Append('$');
                }
                else if (!match.Groups["close"].Success)
                {
                    open++;
                    result.Append(match.Groups["tag"].Value switch { "i" => "\\emph{", "b" => "\\textbf{", "sub" => "\\textsubscript{", _ => "\\textsuperscript{" });
                }
                else if (open > 0)
                {
                    open--;
                    result.Append('}');
                }
            }

            return result.Append(Escape(value.Substring(at))).Append('}', open).ToString();
        }

        private static string Escape(string text)
        {
            return Special.Replace(text, m => m.Value switch
            {
                "\\" => "\\textbackslash{}",
                "~" => "\\textasciitilde{}",
                "^" => "\\textasciicircum{}",
                _ => "\\" + m.Value
            });
        }
    }
}
