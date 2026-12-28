using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using Scholarr.Common.Extensions;
using Scholarr.Core.Books.Citations;

namespace Scholarr.Core.MediaFiles.PdfDetails
{
    // What Scholarr writes into a PDF (#61), as plain text
    public class PaperDetails
    {
        private static readonly Regex Tags = new ("</?(i|b|sub|sup)>", RegexOptions.Compiled);

        public string Title { get; set; }
        public List<string> Authors { get; set; } = new ();
        public string Journal { get; set; }
        public string Publisher { get; set; }
        public string Volume { get; set; }
        public string Issue { get; set; }
        public string Pages { get; set; }
        public string Date { get; set; }
        public string Doi { get; set; }
        public string ArxivId { get; set; }

        // The same details as an exported citation
        public static PaperDetails From(CslItem item)
        {
            return new PaperDetails
            {
                Title = Tags.Replace(item.Title ?? string.Empty, string.Empty),
                Authors = (item.Author ?? new List<CslName>()).Select(a => a.Literal ?? string.Join(" ", new[] { a.Given, a.Family, a.Suffix }.Where(p => p.IsNotNullOrWhiteSpace()))).ToList(),
                Journal = item.ContainerTitle,
                Publisher = item.Publisher,
                Volume = item.Volume,
                Issue = item.Issue,
                Pages = item.Page,
                Date = item.Issued == null ? null : string.Join("-", item.Issued.DateParts[0].Select(p => p.ToString("00", CultureInfo.InvariantCulture))),
                Doi = item.Doi,
                ArxivId = item.Note?.StartsWith("arXiv:") == true ? item.Note.Substring("arXiv:".Length) : null
            };
        }

        // Where it was published, on one line, since most readers have no field for a journal
        public string Subject()
        {
            var where = Journal ?? Publisher;

            return where.IsNullOrWhiteSpace() ? null : string.Join(", ", new[]
            {
                where,
                Volume.IsNullOrWhiteSpace() ? null : "vol. " + Volume,
                Issue.IsNullOrWhiteSpace() ? null : "no. " + Issue,
                Pages.IsNullOrWhiteSpace() ? null : (Pages.Contains('-') ? "pp. " : "p. ") + Pages,
                Date?.Substring(0, 4)
            }.Where(p => p != null));
        }
    }
}
