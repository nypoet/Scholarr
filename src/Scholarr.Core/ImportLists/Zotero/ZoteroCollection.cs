using System;
using System.Collections.Generic;
using System.Linq;
using FluentValidation.Results;
using Newtonsoft.Json.Linq;
using NLog;
using Scholarr.Common.Extensions;
using Scholarr.Core.Configuration;
using Scholarr.Core.ImportLists.OpenAlex;
using Scholarr.Core.MetadataSource.OpenAlex;
using Scholarr.Core.Notifications.Zotero;
using Scholarr.Core.Parser;
using Scholarr.Core.Parser.Model;
using Scholarr.Core.ThingiProvider;
using Scholarr.Core.Validation;

namespace Scholarr.Core.ImportLists.Zotero
{
    // The papers in a Zotero collection (#158). Only reads from Zotero.
    public class ZoteroCollection : ImportListBase<ZoteroCollectionSettings>
    {
        // The rest follow at later checks
        public const int MaxPapers = 100;

        // How long an entry that was looked up by title is left alone, unless it changes in Zotero
        private static readonly TimeSpan TitleInterval = TimeSpan.FromDays(7);

        private static readonly string[] NotPapers = { "note", "attachment", "annotation", "webpage" };

        private readonly IZoteroProxy _zoteroProxy;
        private readonly IOpenAlexProxy _openAlexProxy;
        private readonly IListPapers _listPapers;
        private readonly IZoteroListEntryRepository _entries;

        public ZoteroCollection(IZoteroProxy zoteroProxy,
                                IOpenAlexProxy openAlexProxy,
                                IListPapers listPapers,
                                IZoteroListEntryRepository entries,
                                IImportListStatusService importListStatusService,
                                IConfigService configService,
                                IParsingService parsingService,
                                Logger logger)
            : base(importListStatusService, configService, parsingService, logger)
        {
            _zoteroProxy = zoteroProxy;
            _openAlexProxy = openAlexProxy;
            _listPapers = listPapers;
            _entries = entries;
        }

        public override string Name => "Zotero Collection";
        public override ImportListType ListType => ImportListType.Program;
        public override TimeSpan MinRefreshInterval => TimeSpan.FromDays(1);

        // These are offered as presets; there is no ready-made collection to offer
        public override IEnumerable<ProviderDefinition> DefaultDefinitions => Enumerable.Empty<ProviderDefinition>();

        private ZoteroSettings Connection => new () { BaseUrl = Settings.BaseUrl, ApiKey = Settings.ApiKey };

        public override IList<ImportListItemInfo> Fetch()
        {
            try
            {
                var papers = Find(WithoutEarlier(_zoteroProxy.GetCollectionItems(Connection, Settings.Collection)));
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

        // Leaves out what was in the collection before, if the user wants that
        private List<JObject> WithoutEarlier(List<JObject> items)
        {
            var noted = _entries.FindByList(Definition.Id).Where(e => e.CheckedAt == null).ToList();

            if (Settings.AddExisting)
            {
                _entries.DeleteMany(noted);
                return items;
            }

            var keys = items.Select(i => i.Value<string>("key")).ToHashSet();

            if (noted.All(e => e.Key != Settings.Collection))
            {
                // The first check, or the first of another collection
                _entries.DeleteMany(noted);
                _entries.InsertMany(keys.Append(Settings.Collection).Select(k => new ZoteroListEntry { ImportListId = Definition.Id, Key = k }).ToList());
                _logger.Info("{0}: leaving out the {1} entries that are in the collection already", Definition.Name, keys.Count);

                return new List<JObject>();
            }

            // One that is taken out and put back later is new
            _entries.DeleteMany(noted.Where(e => e.Key != Settings.Collection && !keys.Contains(e.Key)).ToList());

            var earlier = noted.Select(e => e.Key).ToHashSet();

            return items.Where(i => !earlier.Contains(i.Value<string>("key"))).ToList();
        }

        private List<ImportListItemInfo> Find(List<JObject> items)
        {
            var entries = items.Where(i => !NotPapers.Contains(i.Value<string>("itemType")))
                .Select(i => (Item: i, Title: i.Value<string>("title"), Dois: Dois(ZoteroEntry.From(i))))
                .ToList();

            var works = _openAlexProxy.GetWorksByDoi(entries.SelectMany(e => e.Dois))
                .Where(w => w.Doi.IsNotNullOrWhiteSpace())
                .GroupBy(w => OpenAlexProxy.BareDoi(w.Doi))
                .ToDictionary(g => g.Key, g => g.First());

            var found = new List<WorkResource>();

            foreach (var (_, title, dois) in entries)
            {
                var doi = dois.FirstOrDefault(works.ContainsKey);

                if (doi != null)
                {
                    found.Add(works[doi]);
                }
                else if (dois.Any())
                {
                    _logger.Info("{0}: skipping \"{1}\", OpenAlex doesn't know it", Definition.Name, title);
                }
            }

            var papers = _listPapers.NotInLibrary(found.DistinctBy(w => w.Id), Definition, Settings.ListWorks);

            if (papers.Count < MaxPapers)
            {
                papers.AddRange(FindByTitle(entries.Where(e => !e.Dois.Any()).Select(e => e.Item).ToList(), MaxPapers - papers.Count));
                papers = papers.DistinctBy(p => p.WorkForeignId).ToList();
            }

            if (papers.Count > MaxPapers)
            {
                _logger.Info("{0}: adding {1} papers now; the other {2} follow at later checks", Definition.Name, MaxPapers, papers.Count - MaxPapers);
            }

            return papers.Take(MaxPapers).ToList();
        }

        // One search each, so not at every check
        private List<ImportListItemInfo> FindByTitle(List<JObject> items, int room)
        {
            var present = items.Select(i => i.Value<string>("key")).ToHashSet();
            var looked = _entries.FindByList(Definition.Id).Where(e => e.CheckedAt != null).ToList();

            _entries.DeleteMany(looked.Where(e => !present.Contains(e.Key)).ToList());

            var checkedAt = looked.Where(e => present.Contains(e.Key)).ToDictionary(e => e.Key);
            var papers = new List<ImportListItemInfo>();
            var searches = 0;

            foreach (var item in items)
            {
                var entry = checkedAt.GetValueOrDefault(item.Value<string>("key"));

                if (entry != null && entry.CheckedAt > DateTime.UtcNow - TitleInterval && !(item.Value<DateTime?>("dateModified")?.ToUniversalTime() > entry.CheckedAt))
                {
                    continue;
                }

                if (papers.Count == room || searches == MaxPapers)
                {
                    _logger.Info("{0}: the other papers without a DOI follow at later checks", Definition.Name);
                    break;
                }

                var title = item.Value<string>("title");
                var search = ZoteroTitleMatch.SearchFor(item);

                if (search == null)
                {
                    _logger.Info("{0}: skipping \"{1}\", it needs a DOI, or a title, a year and who wrote it", Definition.Name, title);
                }
                else
                {
                    searches++;

                    var same = _openAlexProxy.SearchWorks(search).Where(w => ZoteroTitleMatch.IsSame(item, w)).ToList();
                    var missing = _listPapers.NotInLibrary(same, Definition, Settings.ListWorks);

                    if (!same.Any())
                    {
                        _logger.Info("{0}: skipping \"{1}\", it has no DOI and OpenAlex has no paper with this title and year by the same people", Definition.Name, title);
                    }
                    else if (missing.Any() && missing.Count == same.Count)
                    {
                        // Otherwise the library has one of them, such as its preprint
                        papers.Add(missing.First());
                    }
                }

                entry ??= new ZoteroListEntry { ImportListId = Definition.Id, Key = item.Value<string>("key") };
                entry.CheckedAt = DateTime.UtcNow;
                _entries.Upsert(entry);
            }

            return papers;
        }

        // The published paper before the preprint
        private static List<string> Dois(ZoteroEntry entry)
        {
            return new[] { entry.Doi, entry.ArxivId == null ? null : "10.48550/arxiv." + entry.ArxivId }
                .Where(d => d.IsNotNullOrWhiteSpace())
                .Select(OpenAlexProxy.BareDoi)
                .Where(d => d.StartsWith("10.") && !d.Contains('|') && !d.Contains(','))
                .ToList();
        }

        protected override void Test(List<ValidationFailure> failures)
        {
            try
            {
                var count = _zoteroProxy.GetCollectionItems(Connection, Settings.Collection).Count(i => !NotPapers.Contains(i.Value<string>("itemType")));

                failures.Add(new ScholarrValidationFailure(nameof(Settings.Collection), count == 1 ? "1 paper is in this collection" : $"{count} papers are in this collection") { IsWarning = true, IsInfo = true });
            }
            catch (ZoteroException e)
            {
                failures.Add(new ValidationFailure(nameof(Settings.ApiKey), e.Message));
            }
            catch (Exception e)
            {
                _logger.Warn(e, "Zotero test failed");
                failures.Add(new ValidationFailure(string.Empty, "Couldn't reach Zotero: " + e.Message));
            }
        }

        public override object RequestAction(string action, IDictionary<string, string> query)
        {
            if (action != "getCollections")
            {
                return new { };
            }

            var libraries = Settings.ApiKey.IsNullOrWhiteSpace() ? new List<ZoteroLibrary>() : _zoteroProxy.GetLibraries(Connection, false);

            // Without the libraries themselves
            return new { options = libraries.Where(l => l.Value.Split('/').Length > 2).Select(l => new { value = l.Value, name = l.Name }) };
        }
    }
}
