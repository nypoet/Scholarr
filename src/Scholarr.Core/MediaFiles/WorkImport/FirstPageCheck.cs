using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using NLog;
using Scholarr.Common.Extensions;
using Scholarr.Core.Books;
using UglyToad.PdfPig;

namespace Scholarr.Core.MediaFiles.WorkImport
{
    public interface IFirstPageCheck
    {
        // Why a downloaded PDF isn't the work, or null when it is or can't be told
        string Check(string path, Work work);

        // The text of a PDF's first page, or null when there is none
        string Read(string path);
    }

    // Reads a downloaded PDF's first page and refuses it only when it clearly names another paper
    // (#65): a DOI or arXiv ID that isn't the work's, with the work's title nowhere on the page.
    // Accepted manuscripts and scans often show neither, so finding nothing is not a reason to refuse.
    public class FirstPageCheck : IFirstPageCheck
    {
        private static readonly TimeSpan TimeLimit = TimeSpan.FromSeconds(20);

        private static readonly Regex DoiRegex = new (@"\b10\.\d{4,9}/[^\s""<>]+", RegexOptions.Compiled);
        private static readonly Regex ArxivRegex = new (@"arXiv:\s*((?:\d{4}\.\d{4,5})|(?:[a-z\-]+(?:\.[A-Z]{2})?/\d{7}))(?:v\d+)?", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex NotLetterOrDigit = new (@"[^\p{L}\p{Nd}]+", RegexOptions.Compiled);

        private readonly Logger _logger;

        public FirstPageCheck(Logger logger)
        {
            _logger = logger;
        }

        public string Check(string path, Work work)
        {
            var text = Read(path);

            if (text == null)
            {
                _logger.Debug("Couldn't read the first page of {0}; not checked", path);
                return null;
            }

            var result = Compare(text, work);

            if (result.Confirmed)
            {
                return null;
            }

            if (result.Other != null)
            {
                return $"Page 1 names another paper ({result.Other}), not \"{work.Title}\"";
            }

            _logger.Info("Couldn't confirm that {0} is \"{1}\": page 1 shows no DOI, arXiv ID or title to compare", path, work.Title);
            return null;
        }

        // In the order the page names them
        public static (List<string> Dois, List<string> ArxivIds) Ids(string text)
        {
            return (DoiRegex.Matches(text).Select(m => m.Value.TrimEnd('.', ',', ';', ')', ']').ToLowerInvariant()).Distinct().ToList(),
                    ArxivRegex.Matches(text).Select(m => m.Groups[1].Value.ToLowerInvariant()).Distinct().ToList());
        }

        public static (bool Confirmed, string Other) Compare(string text, Work work)
        {
            var (dois, arxivIds) = Ids(text);

            var doi = work.Doi?.ToLowerInvariant();
            var arxivId = work.ArxivId?.ToLowerInvariant();

            if ((doi != null && dois.Contains(doi)) ||
                (arxivId != null && arxivIds.Contains(arxivId)) ||
                HasTitle(text, work.Title))
            {
                return (true, null);
            }

            var other = dois.Select(d => "DOI " + d)
                .Concat(arxivIds.Select(a => "arXiv " + a))
                .FirstOrDefault();

            return (false, other);
        }

        // The title's letters and digits in order, ignoring spacing, line breaks and punctuation; a
        // long title only needs its start, since page 1 may break it around a subtitle
        public static bool HasTitle(string text, string title)
        {
            var wanted = Squash(title);

            if (wanted.Length < 10)
            {
                return false;
            }

            return Squash(text).Contains(wanted.Length > 60 ? wanted.Substring(0, 60) : wanted);
        }

        public static string Squash(string text)
        {
            return NotLetterOrDigit.Replace(text ?? string.Empty, string.Empty).ToLowerInvariant();
        }

        public string Read(string path)
        {
            var read = Task.Run(() =>
            {
                using var document = PdfDocument.Open(path);

                if (document.NumberOfPages == 0)
                {
                    return null;
                }

                // The words, since the raw text runs lines together ("…s17102346Extrinsic"), and the
                // raw text too, since the words leave out arXiv's rotated margin stamp
                var page = document.GetPage(1);

                return string.Join(" ", page.GetWords().Select(w => w.Text)) + "\n" + page.Text;
            });

            try
            {
                if (!read.Wait(TimeLimit))
                {
                    _logger.Debug("Reading the first page of {0} took more than {1}s", path, TimeLimit.TotalSeconds);
                    return null;
                }

                // Some PDFs draw "fi" as one character, also in a DOI
                return read.Result.IsNullOrWhiteSpace() ? null : read.Result.Normalize(NormalizationForm.FormKC);
            }
            catch (AggregateException ex)
            {
                _logger.Debug(ex.InnerException, "Couldn't read the first page of {0}", path);
                return null;
            }
        }
    }
}
