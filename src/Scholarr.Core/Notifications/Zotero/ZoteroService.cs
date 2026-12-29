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
        Complete
    }

    public interface IZoteroService
    {
        ZoteroResult Send(ZoteroSettings settings, int workId);
    }

    // Adds papers to a Zotero library (#156). Never deletes anything there, and never changes
    // something that is filled in already.
    public class ZoteroService : IZoteroService
    {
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

        public ZoteroResult Send(ZoteroSettings settings, int workId)
        {
            var item = ZoteroMapper.From(_citationExportService.ExportByWork(new List<int> { workId })[workId],
                                         _workVersionService.GetWorkVersionsByWork(workId).ShownOverview());

            var parts = (settings.Library ?? string.Empty).Split('/', StringSplitOptions.RemoveEmptyEntries);
            var path = parts.Length < 2 ? null : $"{parts[0]}/{parts[1]}";
            var library = _libraries.Get($"{settings.BaseUrl} {settings.ApiKey} {path}", () => new KnownLibrary { Path = path });

            // One at a time, or two imports could both add the same paper
            lock (library)
            {
                library.Path ??= _proxy.GetKey(settings).OwnLibrary;

                for (var attempt = 1; attempt <= MaxAttempts; attempt++)
                {
                    Refresh(settings, library);

                    var result = AddOrFillIn(settings, library, item, parts.Length > 2 ? parts[2] : null);

                    if (result != null)
                    {
                        _logger.Debug("Zotero: {0} {1}", item.Value<string>("title"), result);
                        return result.Value;
                    }
                }
            }

            throw new ZoteroException("The Zotero library kept changing while Scholarr was adding a paper");
        }

        // Null when somebody else changed the library at the same time
        private ZoteroResult? AddOrFillIn(ZoteroSettings settings, KnownLibrary library, JObject item, string collection)
        {
            var paper = ZoteroEntry.From(item);

            foreach (var entry in library.Entries.Values.Where(paper.IsSamePaper).OrderByDescending(e => e.Doi != null && e.Doi == paper.Doi).ToList())
            {
                var existing = _proxy.GetItem(settings, library.Path, entry.Key);

                if (existing == null)
                {
                    library.Entries.Remove(entry.Key);
                    continue;
                }

                var changes = Missing(existing, item);

                if (!changes.HasValues)
                {
                    return ZoteroResult.Complete;
                }

                return _proxy.Update(settings, library.Path, entry.Key, changes, existing.Value<int>("version")) ? ZoteroResult.FilledIn : null;
            }

            var added = (JObject)item.DeepClone();
            added["collections"] = collection == null ? new JArray() : new JArray(collection);
            added["tags"] = new JArray();
            added["relations"] = new JObject();

            var created = _proxy.Create(settings, library.Path, added, library.Version);

            if (created == null)
            {
                return null;
            }

            added["key"] = created.Value.Key;
            library.Entries[created.Value.Key] = ZoteroEntry.From(added);
            library.Version = created.Value.Version;

            return ZoteroResult.Added;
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
