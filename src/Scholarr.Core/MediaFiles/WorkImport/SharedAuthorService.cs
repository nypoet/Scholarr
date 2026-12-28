using System.Collections.Generic;
using System.Linq;
using NLog;
using Scholarr.Common.Extensions;
using Scholarr.Core.Books;
using Scholarr.Core.DecisionEngine;
using Scholarr.Core.MetadataSource.OpenAlex;
using Scholarr.Core.Parser;
using Scholarr.Core.Parser.Model;

namespace Scholarr.Core.MediaFiles.WorkImport
{
    public interface ISharedAuthorService
    {
        // Files each paper that is new to the library under the author most of the papers share
        // With addOnly, papers of other researchers are left alone
        void FileUnderSharedAuthors(List<ImportDecision<LocalWork>> decisions, List<string> addOnly = null);

        // What FileUnderSharedAuthors would do, for the user to choose from (#144)
        void Preview(List<ImportDecision<LocalWork>> decisions);
        MissingResearchers LastPreview { get; }
    }

    // Without this every paper brings in its own first author: 18 researchers for 23 papers that all
    // have one author in common (#143)
    public class SharedAuthorService : ISharedAuthorService
    {
        private const int MinPapers = 2;

        private readonly IResearcherService _researcherService;
        private readonly Logger _logger;

        public MissingResearchers LastPreview { get; private set; } = new ();

        public SharedAuthorService(IResearcherService researcherService, Logger logger)
        {
            _researcherService = researcherService;
            _logger = logger;
        }

        public void Preview(List<ImportDecision<LocalWork>> decisions)
        {
            FileUnderSharedAuthors(decisions);

            LastPreview = new MissingResearchers
            {
                Researchers = NewPapers(decisions).GroupBy(d => d.Item.Researcher.ForeignResearcherId)
                    .Select(g => new MissingResearcher
                    {
                        ForeignResearcherId = g.Key,
                        Name = g.First().Item.Researcher.Name,
                        InLibrary = InLibrary(g.First().Item.Researcher),
                        FileCount = g.Count(),
                        Titles = g.DistinctBy(d => d.Item.Work.ForeignWorkId).Select(d => d.Item.Work.Title).OrderBy(t => t).ToList()
                    })
                    .OrderByDescending(r => r.Titles.Count)
                    .ThenBy(r => r.Name)
                    .ToList(),
                KnownFiles = decisions.Count(d => d.Approved && d.Item.Work?.Id > 0),
                LeftFiles = decisions.Count(d => !d.Approved)
            };
        }

        public void FileUnderSharedAuthors(List<ImportDecision<LocalWork>> decisions, List<string> addOnly = null)
        {
            // Two files of one paper, such as a preprint and the published version, are one paper
            var papers = NewPapers(decisions).Where(d => !InLibrary(d.Item.Researcher))
                .GroupBy(d => d.Item.Work.ForeignWorkId)
                .Select(g => (Files: g.ToList(), Authors: Authors(g.First().Item.Work)))
                .ToList();

            while (papers.Any())
            {
                var shared = papers.SelectMany(p => p.Authors)
                    .GroupBy(a => a.ForeignResearcherId)
                    .Where(g => g.Count() >= MinPapers)
                    .OrderByDescending(g => g.Count())
                    .ThenByDescending(g => g.Count(a => a.Position == 1))
                    .ThenBy(g => g.Sum(a => a.Position))
                    .FirstOrDefault();

                if (shared == null)
                {
                    break;
                }

                _logger.Debug("{0} is an author of {1} of the papers", shared.First().Name, shared.Count());

                foreach (var file in papers.Where(p => Has(p.Authors, shared.Key)).SelectMany(p => p.Files))
                {
                    FileUnder(shared.First(), file.Item);
                }

                papers.RemoveAll(p => Has(p.Authors, shared.Key));
            }

            foreach (var file in papers.SelectMany(p => p.Files))
            {
                file.Reject(new Rejection("None of its authors is in the library or on another of the files"));
            }

            if (addOnly != null)
            {
                foreach (var file in NewPapers(decisions).Where(d => !addOnly.Contains(d.Item.Researcher.ForeignResearcherId)).ToList())
                {
                    file.Reject(new Rejection("Its researcher was not chosen"));
                }
            }
        }

        private static IEnumerable<ImportDecision<LocalWork>> NewPapers(List<ImportDecision<LocalWork>> decisions)
        {
            return decisions.Where(d => d.Approved && d.Item.Work != null && d.Item.Work.Id == 0);
        }

        private bool InLibrary(Researcher researcher)
        {
            return researcher.Id > 0 || _researcherService.FindById(researcher.ForeignResearcherId) != null;
        }

        private static List<WorkAuthor> Authors(Work work)
        {
            return (work.WorkAuthors?.Value ?? new List<WorkAuthor>())
                .Where(a => a.ForeignResearcherId.IsNotNullOrWhiteSpace())
                .DistinctBy(a => a.ForeignResearcherId)
                .ToList();
        }

        private static bool Has(List<WorkAuthor> authors, string id)
        {
            return authors.Any(a => a.ForeignResearcherId == id);
        }

        private static void FileUnder(WorkAuthor author, LocalWork file)
        {
            var metadata = OpenAlexMapper.MapResearcherMetadata(new AuthorResource { Id = author.ForeignResearcherId, DisplayName = author.Name, Orcid = author.Orcid });
            var researcher = new Researcher { Metadata = metadata, CleanName = metadata.Name.CleanResearcherName() };

            // Keeps the quality profile the file was judged by
            researcher.UseDbFieldsFrom(file.Researcher);

            file.Researcher = researcher;
            file.Work.Researcher = researcher;
            file.Work.ResearcherMetadata = metadata;
        }
    }
}
