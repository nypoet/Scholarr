using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using NLog;
using Scholarr.Common.Cache;
using Scholarr.Common.Extensions;
using Scholarr.Core.Books;
using Scholarr.Core.Books.Citations;

namespace Scholarr.Core.Notifications.Zotero
{
    public enum ZoteroResult
    {
        Added,
        FilledIn,
        Complete,
        Refused
    }

    public interface IZoteroService
    {
        // By work ID. At most BatchSize at once
        Dictionary<int, ZoteroResult> Send(ZoteroSettings settings, List<int> workIds);
    }

    // Adds papers to a Zotero library (#156). Never deletes anything there, and never changes
    // something that is filled in already.
    public class ZoteroService : IZoteroService
    {
        // The most that Zotero takes in one request
        public const int BatchSize = 50;

        private const int MaxAttempts = 5;

        private readonly IZoteroProxy _proxy;
        private readonly ICitationExportService _citationExportService;
        private readonly IWorkVersionService _workVersionService;
        private readonly ICached<KnownLibrary> _libraries;
        private readonly Logger _logger;

        public ZoteroService(IZoteroProxy proxy,
                             ICitationExportService citationExportService,
                             IWorkVersionService workVersionService,
                             ICacheManager cacheManager,
                             Logger logger)
        {
            _proxy = proxy;
            _citationExportService = citationExportService;
            _workVersionService = workVersionService;
            _libraries = cacheManager.GetCache<KnownLibrary>(GetType());
            _logger = logger;
        }

        // What the library holds, so that after the first time only the changes are asked for
        private class KnownLibrary
        {
            public string Path { get; set; }
            public int Version { get; set; }
            public Dictionary<string, ZoteroEntry> Entries { get; } = new ();
        }

        private class Paper
        {
            public Paper(int workId, JObject item)
            {
                WorkId = workId;
                Item = item;
                Entry = ZoteroEntry.From(item);
            }

            public int WorkId { get; }
            public JObject Item { get; }
            public ZoteroEntry Entry { get; }
        }

        public Dictionary<int, ZoteroResult> Send(ZoteroSettings settings, List<int> workIds)
        {
            var abstracts = _workVersionService.GetWorkVersionsByWork(workIds).ToLookup(v => v.WorkId);
            var waiting = _citationExportService.ExportByWork(workIds)
                .Select(w => new Paper(w.Key, ZoteroMapper.From(w.Value, abstracts[w.Key].ShownOverview())))
                .ToList();

            var parts = (settings.Library ?? string.Empty).Split('/', StringSplitOptions.RemoveEmptyEntries);
            var path = parts.Length < 2 ? null : $"{parts[0]}/{parts[1]}";
            var library = _libraries.Get($"{settings.BaseUrl} {settings.ApiKey} {path}", () => new KnownLibrary { Path = path });
            var results = new Dictionary<int, ZoteroResult>();

            // One at a time, or two imports could both add the same paper
            lock (library)
            {
                library.Path ??= _proxy.GetKey(settings).OwnLibrary;

                // Again for papers that somebody else changed at the same time
                for (var attempt = 1; waiting.Any(); attempt++)
                {
                    if (attempt > MaxAttempts)
                    {
                        throw new ZoteroException("The Zotero library kept changing while Scholarr was adding papers");
                    }

                    Refresh(settings, library);

                    var known = Known(settings, library, waiting);

                    // Adding comes first, since filling in changes the library's version
                    Add(settings, library, waiting.Except(known.Keys).ToList(), parts.Length > 2 ? parts[2] : null, results);
                    FillIn(settings, library, known, results);
                    waiting.RemoveAll(p => results.ContainsKey(p.WorkId));
                }
            }

            return results;
        }

        // The papers the library has, each with its item there
        private Dictionary<Paper, JObject> Known(ZoteroSettings settings, KnownLibrary library, List<Paper> papers)
        {
            var found = papers.ToDictionary(p => p, p => library.Entries.Values.Where(p.Entry.IsSamePaper).OrderByDescending(e => e.Doi != null && e.Doi == p.Entry.Doi).Select(e => e.Key).ToList());
            var keys = found.Values.SelectMany(k => k).Distinct().ToList();
            var existing = keys.Any() ? _proxy.GetItems(settings, library.Path, keys) : new Dictionary<string, JObject>();

            foreach (var key in keys.Where(k => !existing.ContainsKey(k)))
            {
                library.Entries.Remove(key);
            }

            return found.Select(f => (Paper: f.Key, Key: f.Value.FirstOrDefault(existing.ContainsKey)))
                .Where(f => f.Key != null)
                .ToDictionary(f => f.Paper, f => existing[f.Key]);
        }

        private void FillIn(ZoteroSettings settings, KnownLibrary library, Dictionary<Paper, JObject> known, Dictionary<int, ZoteroResult> results)
        {
            foreach (var (paper, existing) in known)
            {
                var changes = Missing(existing, paper.Item);

                if (!changes.HasValues)
                {
                    results[paper.WorkId] = ZoteroResult.Complete;
                }
                else if (_proxy.Update(settings, library.Path, existing.Value<string>("key"), changes, existing.Value<int>("version")))
                {
                    results[paper.WorkId] = ZoteroResult.FilledIn;
                }
            }
        }

        private void Add(ZoteroSettings settings, KnownLibrary library, List<Paper> papers, string collection, Dictionary<int, ZoteroResult> results)
        {
            // Two works can be the same paper to Zotero; the second one then waits for the next round
            var different = new List<Paper>();

            foreach (var paper in papers.Where(p => !different.Any(d => d.Entry.IsSamePaper(p.Entry))))
            {
                different.Add(paper);
            }

            if (different.Empty())
            {
                return;
            }

            var items = different.Select(p =>
            {
                var item = (JObject)p.Item.DeepClone();
                item["collections"] = collection == null ? new JArray() : new JArray(collection);
                item["tags"] = new JArray();
                item["relations"] = new JObject();

                return item;
            }).ToList();

            var created = _proxy.Create(settings, library.Path, items, library.Version);

            if (created == null)
            {
                return;
            }

            foreach (var (place, key) in created.Keys)
            {
                items[place]["key"] = key;
                library.Entries[key] = ZoteroEntry.From(items[place]);
                results[different[place].WorkId] = ZoteroResult.Added;
            }

            foreach (var (place, reason) in created.Refused)
            {
                _logger.Warn("Zotero didn't accept {0}: {1}", items[place].Value<string>("title"), reason);
                results[different[place].WorkId] = ZoteroResult.Refused;
            }

            library.Version = created.Version;
        }

        private void Refresh(ZoteroSettings settings, KnownLibrary library)
        {
            var (items, version) = _proxy.GetItems(settings, library.Path, library.Version);

            foreach (var entry in items.Select(ZoteroEntry.From))
            {
                library.Entries[entry.Key] = entry;
            }

            library.Version = version;
        }

        // Only fields that this type of entry has, and that are empty
        private static JObject Missing(JObject existing, JObject item)
        {
            var changes = new JObject();

            foreach (var (name, value) in item)
            {
                if (name != "itemType" && existing.TryGetValue(name, out var old) && IsEmpty(old))
                {
                    changes[name] = value;
                }
            }

            // Better BibTeX's own way to keep a key
            if (existing.Value<string>("extra")?.Contains("Citation Key:", StringComparison.OrdinalIgnoreCase) == true)
            {
                changes.Remove("citationKey");
            }

            return changes;
        }

        private static bool IsEmpty(JToken value)
        {
            return value is JArray list ? !list.Any() : value.ToString().IsNullOrWhiteSpace();
        }
    }
}
