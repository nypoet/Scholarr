using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Text.RegularExpressions;
using FluentValidation.Results;
using Newtonsoft.Json.Linq;
using NLog;
using Scholarr.Common.Extensions;
using Scholarr.Common.Http;
using Scholarr.Core.Books;
using Scholarr.Core.Configuration;
using Scholarr.Core.ImportLists.Exclusions;
using Scholarr.Core.MetadataSource;
using Scholarr.Core.MetadataSource.OpenAlex;
using Scholarr.Core.Parser;
using Scholarr.Core.Parser.Model;
using Scholarr.Core.ThingiProvider;
using Scholarr.Core.Validation;

namespace Scholarr.Core.ImportLists.OpenAlex
{
    // New papers that match an OpenAlex search (#102). A check goes through the results newest first,
    // passes over papers the library has or excludes, and stops at the list's limit, so older papers
    // follow at later checks.
    public class OpenAlexSearch : ImportListBase<OpenAlexSearchSettings>
    {
        public const int PageSize = 200;

        // Keeps a very broad search within the daily budget; the newest papers come first
        public const int MaxPages = 50;

        private static readonly Regex IssnRegex = new (@"^\d{4}-\d{3}[\dX]$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private readonly IOpenAlexProxy _proxy;
        private readonly IResearcherService _researcherService;
        private readonly IWorkService _workService;
        private readonly IImportListExclusionService _exclusionService;
        private readonly IMergedWorks _mergedWorks;

        public OpenAlexSearch(IOpenAlexProxy proxy,
                              IResearcherService researcherService,
                              IWorkService workService,
                              IImportListExclusionService exclusionService,
                              IMergedWorks mergedWorks,
                              IImportListStatusService importListStatusService,
                              IConfigService configService,
                              IParsingService parsingService,
                              Logger logger)
            : base(importListStatusService, configService, parsingService, logger)
        {
            _proxy = proxy;
            _researcherService = researcherService;
            _workService = workService;
            _exclusionService = exclusionService;
            _mergedWorks = mergedWorks;
        }

        public override string Name => "OpenAlex Search";
        public override ImportListType ListType => ImportListType.Program;
        public override TimeSpan MinRefreshInterval => TimeSpan.FromDays(1);

        // These are offered as presets; there is no ready-made search to offer
        public override IEnumerable<ProviderDefinition> DefaultDefinitions => Enumerable.Empty<ProviderDefinition>();

        public override IList<ImportListItemInfo> Fetch()
        {
            try
            {
                var papers = NewPapers(BuildSearch(Settings, FindSource(), FindInstitution()));
                _importListStatusService.RecordSuccess(Definition.Id);

                return papers;
            }
            catch (Exception)
            {
                // Waits longer after each failure instead of asking again every few minutes
                _importListStatusService.RecordFailure(Definition.Id);
                throw;
            }
        }

        private List<ImportListItemInfo> NewPapers((string Filter, string Search) search)
        {
            var papers = new List<ImportListItemInfo>();
            var researchers = _researcherService.GetAllResearchers().Select(a => a.ForeignResearcherId).ToHashSet();
            var cursor = "*";

            for (var page = 0; cursor != null; page++)
            {
                if (page == MaxPages)
                {
                    _logger.Info("{0} matches more than {1} papers; only the newest are checked", Definition.Name, MaxPages * PageSize);
                    break;
                }

                var found = _proxy.FindWorks(search.Filter, search.Search, cursor, PageSize);
                var works = found.Results ?? new List<WorkResource>();

                foreach (var paper in NotInLibrary(works.Select(w => ToItem(w, researchers)).Where(i => i != null).ToList()))
                {
                    papers.Add(paper);

                    if (papers.Count == Settings.MaxPapers)
                    {
                        _logger.Info("{0}: adding {1} papers now; any others follow at later checks", Definition.Name, papers.Count);
                        return papers;
                    }
                }

                cursor = works.Any() ? found.Meta?.NextCursor : null;
            }

            return papers;
        }

        // Filed under the same researcher as in OpenAlexProvider: the first author in the library,
        // otherwise the first author. A work without a title or authors can't be added.
        private ImportListItemInfo ToItem(WorkResource work, HashSet<string> researchers)
        {
            var authors = (work.Authorships ?? new List<AuthorshipResource>()).Select(a => a.Author).Where(a => a?.Id != null).ToList();
            var owner = authors.FirstOrDefault(a => researchers.Contains(OpenAlexProxy.ShortId(a.Id))) ?? authors.FirstOrDefault();

            if (owner == null || owner.DisplayName.IsNullOrWhiteSpace() || work.Title.IsNullOrWhiteSpace())
            {
                return null;
            }

            return new ImportListItemInfo
            {
                ImportListId = Definition.Id,
                ImportList = Definition.Name,
                Researcher = owner.DisplayName,
                ResearcherForeignId = OpenAlexProxy.ShortId(owner.Id),
                Work = work.Title,
                WorkForeignId = OpenAlexProxy.ShortId(work.Id),
                ListWorks = (ListWorksTypes)Settings.ListWorks
            };
        }

        private IEnumerable<ImportListItemInfo> NotInLibrary(List<ImportListItemInfo> items)
        {
            var ids = items.Select(i => i.WorkForeignId).ToList();

            // No researcher has ID 0, so this finds the works by their IDs only
            var known = _workService.GetWorksForRefresh(0, ids).Select(b => b.ForeignWorkId).ToHashSet();
            known.UnionWith(_exclusionService.FindByForeignId(ids.Concat(items.Select(i => i.ResearcherForeignId)).Distinct().ToList()).Select(e => e.ForeignId));

            return items.Where(i => !known.Contains(i.WorkForeignId) &&
                                    !known.Contains(i.ResearcherForeignId) &&
                                    _mergedWorks.PublishedWork(i.WorkForeignId) == null);
        }

        public static (string Filter, string Search) BuildSearch(OpenAlexSearchSettings settings, string source, string institution)
        {
            var link = OpenAlexSearchLink.Parse(settings.Link);
            var filters = new List<string>();

            if (link?.Filter.IsNotNullOrWhiteSpace() ?? false)
            {
                filters.Add(link.Filter);
            }

            if (settings.Words.IsNotNullOrWhiteSpace())
            {
                // A comma, a bar and an exclamation mark separate or turn around filters
                filters.Add("title_and_abstract.search:" + Regex.Replace(settings.Words, @"[,|!\s]+", " ").Trim());
            }

            if (source != null)
            {
                filters.Add((IssnRegex.IsMatch(source) ? "primary_location.source.issn:" : "primary_location.source.id:") + source);
            }

            if (institution != null)
            {
                filters.Add("authorships.institutions.lineage:" + institution);
            }

            filters.Add("from_publication_date:" + settings.PublishedSince.Trim());

            // Journals date papers a few months ahead; later dates are mistakes
            filters.Add("to_publication_date:" + DateTime.UtcNow.AddYears(1).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));

            return (string.Join(",", filters), link?.Search);
        }

        private string FindSource(List<ValidationFailure> notes = null)
        {
            var journal = Settings.Journal?.Trim();

            return journal.IsNullOrWhiteSpace() ? null
                : IssnRegex.IsMatch(journal) ? journal.ToUpperInvariant()
                : FindByName("sources", journal, nameof(Settings.Journal), notes);
        }

        private string FindInstitution(List<ValidationFailure> notes = null)
        {
            return Settings.Institution.IsNullOrWhiteSpace() ? null : FindByName("institutions", Settings.Institution.Trim(), nameof(Settings.Institution), notes);
        }

        // OpenAlex puts the best match first. Test says which one that is.
        private string FindByName(string kind, string name, string field, List<ValidationFailure> notes)
        {
            var found = _proxy.FindByName(kind, name);
            var match = found.FirstOrDefault(f => string.Equals(f.DisplayName, name, StringComparison.OrdinalIgnoreCase)) ?? found.FirstOrDefault();

            if (match == null)
            {
                throw new OpenAlexSearchException(field, $"OpenAlex knows no {field.ToLowerInvariant()} called \"{name}\"");
            }

            notes?.Add(new ScholarrValidationFailure(field, $"Uses {match.DisplayName}") { IsWarning = true, IsInfo = true });

            return OpenAlexProxy.ShortId(match.Id);
        }

        protected override void Test(List<ValidationFailure> failures)
        {
            try
            {
                var (filter, search) = BuildSearch(Settings, FindSource(failures), FindInstitution(failures));
                var count = _proxy.FindWorks(filter, search, "*", 1).Meta?.Count ?? 0;

                failures.Add(new ScholarrValidationFailure(nameof(Settings.PublishedSince), CountNote(count)) { IsWarning = true, IsInfo = true });
            }
            catch (OpenAlexSearchException ex)
            {
                failures.Add(new ValidationFailure(ex.Field, ex.Message));
            }
            catch (MetadataProviderException ex)
            {
                failures.Add(new ValidationFailure(string.Empty, ex.Message));
            }
            catch (HttpException ex) when (ex.Response.StatusCode == HttpStatusCode.BadRequest)
            {
                var field = Settings.Link.IsNotNullOrWhiteSpace() ? nameof(Settings.Link) : string.Empty;
                failures.Add(new ValidationFailure(field, "OpenAlex can't use this search: " + Reason(ex.Response.Content)));
            }
        }

        private string CountNote(int count)
        {
            var note = count switch
            {
                0 => "No papers match yet",
                1 => "1 paper matches",
                _ => $"{count.ToString("N0", CultureInfo.InvariantCulture)} papers match"
            };

            return count > MaxPages * PageSize ? $"{note}. Only the newest {MaxPages * PageSize:N0} are checked" : note;
        }

        // The first sentence; OpenAlex may go on to list every filter it has
        private static string Reason(string content)
        {
            try
            {
                return JObject.Parse(content).Value<string>("message")?.Split(". ")[0].TrimEnd('.') ?? "bad request";
            }
            catch (Newtonsoft.Json.JsonException)
            {
                return "bad request";
            }
        }
    }

    // A name in the list's settings that OpenAlex doesn't know
    public class OpenAlexSearchException : Exception
    {
        public string Field { get; }

        public OpenAlexSearchException(string field, string message)
            : base(message)
        {
            Field = field;
        }
    }
}
