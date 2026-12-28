using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FluentValidation.Results;
using NLog;
using Scholarr.Common.Extensions;
using Scholarr.Common.Http;
using Scholarr.Core.Books;
using Scholarr.Core.Configuration;
using Scholarr.Core.Datastore;
using Scholarr.Core.Download.Clients.Direct;
using Scholarr.Core.IndexerSearch.Definitions;
using Scholarr.Core.Parser;
using Scholarr.Core.Parser.Model;

namespace Scholarr.Core.Indexers.OpenAccess
{
    // Offers the open copies Scholarr already knows about (arXiv, and publisher and repository
    // copies from OpenAlex) as Direct releases (#64). It reads only the local database and never
    // calls a provider, so searches never wait on one. Only copies marked open with a direct PDF
    // link are offered; the Direct download client fetches them through the safe downloader.
    // With a Wiley token and the closed-access switch on, Wiley works with no open published copy
    // are also offered Wiley's published PDF through the TDM API, marked "needs access" (#84).
    public class OpenAccess : IndexerBase<OpenAccessSettings>
    {
        // RSS sync offers at most this many copies, for the newest wanted works first
        public const int RssLimit = 100;

        private readonly IWorkService _workService;
        private readonly IWorkCutoffService _workCutoffService;
        private readonly IWorkVersionService _workVersionService;
        private readonly IResearcherService _researcherService;
        private readonly IWileyTdm _wileyTdm;

        public OpenAccess(IWorkService workService,
                          IWorkCutoffService workCutoffService,
                          IWorkVersionService workVersionService,
                          IResearcherService researcherService,
                          IWileyTdm wileyTdm,
                          IIndexerStatusService indexerStatusService,
                          IConfigService configService,
                          IParsingService parsingService,
                          Logger logger)
            : base(indexerStatusService, configService, parsingService, logger)
        {
            _workService = workService;
            _workCutoffService = workCutoffService;
            _workVersionService = workVersionService;
            _researcherService = researcherService;
            _wileyTdm = wileyTdm;
        }

        public override string Name => "Open Access";
        public override DownloadProtocol Protocol => DownloadProtocol.Direct;
        public override bool SupportsRss => true;
        public override bool SupportsSearch => true;

        public override Task<IList<ReleaseInfo>> FetchRecent()
        {
            // Monitored works with no file, then those below the cutoff, newest first
            var wanted = Wanted(_workService.WorksWithoutFiles)
                .Concat(Wanted(_workCutoffService.WorksWhereCutoffUnmet))
                .DistinctBy(b => b.Id)
                .OrderByDescending(b => b.ReleaseDate ?? DateTime.MinValue)
                .ToList();

            var authors = new Dictionary<int, string>();
            var releases = ReleasesFor(wanted, b => ResearcherName(authors, b)).Take(RssLimit);

            return Task.FromResult(CleanupReleases(releases));
        }

        public override Task<IList<ReleaseInfo>> Fetch(WorkSearchCriteria searchCriteria)
        {
            return Task.FromResult(CleanupReleases(ReleasesFor(searchCriteria.Works, _ => searchCriteria.Researcher.Name)));
        }

        public override Task<IList<ReleaseInfo>> Fetch(ResearcherSearchCriteria searchCriteria)
        {
            return Task.FromResult(CleanupReleases(ReleasesFor(searchCriteria.Works, _ => searchCriteria.Researcher.Name)));
        }

        public override HttpRequest GetDownloadRequest(string link)
        {
            return new HttpRequest(link);
        }

        protected override Task Test(List<ValidationFailure> failures)
        {
            return Task.CompletedTask;
        }

        private static IEnumerable<Work> Wanted(Func<PagingSpec<Work>, PagingSpec<Work>> query)
        {
            var spec = new PagingSpec<Work>
            {
                Page = 1,
                PageSize = RssLimit * 2,
                SortKey = "releaseDate",
                SortDirection = SortDirection.Descending
            };

            spec.FilterClauses.Add(WorkAuthorRepository.WantedSql);

            return query(spec).Records;
        }

        private string ResearcherName(Dictionary<int, string> cache, Work work)
        {
            if (!cache.TryGetValue(work.ResearcherMetadataId, out var name))
            {
                name = _researcherService.GetResearcherByMetadataId(work.ResearcherMetadataId)?.Name ?? string.Empty;
                cache[work.ResearcherMetadataId] = name;
            }

            return name;
        }

        private IEnumerable<ReleaseInfo> ReleasesFor(List<Work> works, Func<Work, string> researcherName)
        {
            if (works == null || !works.Any())
            {
                yield break;
            }

            var copies = _workVersionService.GetWorkVersionsByWork(works.Select(b => b.Id)).ToLookup(e => e.WorkId);
            var wiley = _wileyTdm.OffersClosedAccess;

            foreach (var work in works)
            {
                // A work pinned to one copy (Edit work → Version) is only offered that copy (#64)
                var allowed = copies[work.Id].Where(c => work.AnyVersionOk || c.Monitored).ToList();

                foreach (var copy in allowed.Where(IsOffered))
                {
                    yield return ToRelease(researcherName(work), work, copy);
                }

                var wileyRelease = wiley ? WileyRelease(researcherName, work, copies[work.Id].ToList(), allowed) : null;

                if (wileyRelease != null)
                {
                    yield return wileyRelease;
                }
            }
        }

        // Wiley's published PDF through the user's token, for a Wiley work with no open published
        // copy to download (#84). Wiley sends it only to a network with access to the paper.
        private static DirectReleaseInfo WileyRelease(Func<Work, string> researcherName, Work work, List<WorkVersion> copies, List<WorkVersion> allowed)
        {
            var doi = WileyTdm.Doi(work.Doi);

            if (doi == null || !WileyTdm.IsWiley(doi) || copies.Any(c => c.VersionType == VersionType.Published && IsOffered(c)))
            {
                return null;
            }

            var published = allowed.Where(c => c.VersionType == VersionType.Published).OrderByDescending(c => c.Monitored).FirstOrDefault();

            if (published == null)
            {
                return null;
            }

            return ToRelease(researcherName(work), work, published, WileyTdm.ApiLink(doi), WileyTdm.ClosedAccessLabel);
        }

        public static bool IsOffered(WorkVersion copy)
        {
            return copy.IsOpenAccess &&
                   Uri.TryCreate(copy.PdfUrl, UriKind.Absolute, out var uri) &&
                   (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
        }

        public static DirectReleaseInfo ToRelease(string researcherName, Work work, WorkVersion copy, string pdfUrl = null, string label = null)
        {
            pdfUrl ??= copy.PdfUrl;
            var host = new Uri(pdfUrl).Host;
            var date = copy.ReleaseDate ?? work.ReleaseDate ?? DateTime.UtcNow;

            return new DirectReleaseInfo
            {
                Guid = $"direct:{copy.ForeignVersionId}:{pdfUrl}",
                Title = Title(researcherName, work, copy, label ?? host, date),
                Researcher = researcherName,
                Work = work.Title,
                ForeignWorkId = work.ForeignWorkId,
                DownloadUrl = pdfUrl,
                InfoUrl = copy.Links?.FirstOrDefault()?.Url ?? pdfUrl,
                PublishDate = date,
                Size = 0,
                Source = host,
                Origin = copy.Publisher
            };
        }

        // The title carries the version in words the quality parser reads (#52) and the host, so
        // a failed copy can be blocklisted without blocking the work's other copies
        public static string Title(string researcherName, Work work, WorkVersion copy, string host, DateTime date)
        {
            var arxivId = work.ArxivId.IsNotNullOrWhiteSpace() && copy.ForeignVersionId?.Contains(":arxiv:") == true ?
                work.ArxivId :
                null;

            var version = copy.VersionType switch
            {
                VersionType.Preprint when arxivId != null => $"arXiv {arxivId.Replace('/', '_')}v{copy.ArxivVersion ?? 1}",
                VersionType.Preprint => "Preprint",
                VersionType.Accepted => "Accepted Manuscript",
                VersionType.Published => "Published Version",
                _ => null
            };

            var label = version == null ? host : $"{version}, {host}";

            return $"{researcherName} - {work.Title} ({date.Year}) [{label}] PDF";
        }
    }
}
