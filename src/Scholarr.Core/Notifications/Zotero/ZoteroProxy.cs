using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Scholarr.Common.Http;
using Scholarr.Core.MetadataSource;

namespace Scholarr.Core.Notifications.Zotero
{
    public interface IZoteroProxy
    {
        ZoteroKey GetKey(ZoteroSettings settings);
        List<ZoteroLibrary> GetLibraries(ZoteroSettings settings, bool toWrite = true);

        // What is directly in "users/123/COLL"
        List<JObject> GetCollectionItems(ZoteroSettings settings, string collection);
        (List<JObject> Items, int Version) GetItems(ZoteroSettings settings, string library, int since);

        // By key; without those that are gone or in the trash
        Dictionary<string, JObject> GetItems(ZoteroSettings settings, string library, List<string> keys);

        // Null when the library has changed since that version. At most 50 at once
        ZoteroCreated Create(ZoteroSettings settings, string library, List<JObject> items, int libraryVersion);
        bool Update(ZoteroSettings settings, string library, string key, JObject changes, int itemVersion);
    }

    // By the place of the item in the request
    public class ZoteroCreated
    {
        public int Version { get; set; }
        public Dictionary<int, string> Keys { get; } = new ();
        public Dictionary<int, string> Refused { get; } = new ();
    }

    public class ZoteroKey
    {
        public string OwnLibrary { get; set; }
        public Func<string, bool> CanRead { get; set; }
        public Func<string, bool> CanWrite { get; set; }
    }

    public class ZoteroLibrary
    {
        public ZoteroLibrary(string value, string name)
        {
            Value = value;
            Name = name;
        }

        // As in ZoteroSettings.Library
        public string Value { get; }
        public string Name { get; }
    }

    // https://www.zotero.org/support/dev/web_api/v3/start
    public class ZoteroProxy : IZoteroProxy
    {
        private const int PageSize = 100;

        private static readonly ProviderLimits Limits = new ("Zotero", TimeSpan.Zero, 1) { MaxAttempts = 3, MaxRetryWait = TimeSpan.FromSeconds(30) };

        private readonly IProviderHttpClient _httpClient;
        private DateTime _waitUntil;

        public ZoteroProxy(IProviderHttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        // Replaced in tests, so that they don't really wait
        public Action<TimeSpan> Sleep { get; set; } = Thread.Sleep;

        public ZoteroKey GetKey(ZoteroSettings settings)
        {
            var response = Parse<JObject>(Execute(settings, "keys/current"));
            var access = response["access"];
            var own = "users/" + response.Value<string>("userID");

            bool Allows(string library, string right) => library == own ?
                access?["user"]?.Value<bool?>(right) == true :
                access?["groups"]?["all"]?.Value<bool?>(right) == true || access?["groups"]?[library.Split('/')[1]]?.Value<bool?>(right) == true;

            return new ZoteroKey
            {
                OwnLibrary = own,
                CanRead = library => Allows(library, "library"),
                CanWrite = library => Allows(library, "write")
            };
        }

        public List<ZoteroLibrary> GetLibraries(ZoteroSettings settings, bool toWrite = true)
        {
            var key = GetKey(settings);
            var allowed = toWrite ? key.CanWrite : key.CanRead;
            var libraries = new List<ZoteroLibrary>();

            if (allowed(key.OwnLibrary))
            {
                libraries.Add(new ZoteroLibrary(string.Empty, "My Library"));
                libraries.AddRange(GetCollections(settings, key.OwnLibrary, "My Library"));
            }

            foreach (var group in GetPages(settings, key.OwnLibrary + "/groups").Items)
            {
                var library = "groups/" + group.Value<string>("id");
                var name = group["data"]?.Value<string>("name");

                if (allowed(library))
                {
                    libraries.Add(new ZoteroLibrary(library, name));
                    libraries.AddRange(GetCollections(settings, library, name));
                }
            }

            return libraries;
        }

        public List<JObject> GetCollectionItems(ZoteroSettings settings, string collection)
        {
            var parts = collection.Split('/');

            try
            {
                return GetPages(settings, $"{parts[0]}/{parts[1]}/collections/{parts[2]}/items/top", ("sort", "dateAdded"), ("direction", "asc")).Items
                    .Select(i => (JObject)i["data"])
                    .ToList();
            }
            catch (HttpException e) when (e.Response.StatusCode == HttpStatusCode.NotFound)
            {
                throw new ZoteroException("The collection is no longer in Zotero", e);
            }
        }

        public (List<JObject> Items, int Version) GetItems(ZoteroSettings settings, string library, int since)
        {
            var (items, version) = GetPages(settings, library + "/items/top", ("since", since), ("sort", "dateAdded"), ("direction", "asc"));

            return (items.Select(i => (JObject)i["data"]).ToList(), version);
        }

        public Dictionary<string, JObject> GetItems(ZoteroSettings settings, string library, List<string> keys)
        {
            return keys.Chunk(50)
                .SelectMany(k => Parse<List<JObject>>(Execute(settings, library + "/items", query: new (string, object)[] { ("itemKey", string.Join(",", k)), ("limit", PageSize) })))
                .Select(i => (JObject)i["data"])
                .Where(d => d.Value<int?>("deleted") != 1)
                .ToDictionary(d => d.Value<string>("key"));
        }

        public ZoteroCreated Create(ZoteroSettings settings, string library, List<JObject> items, int libraryVersion)
        {
            HttpResponse response;

            try
            {
                response = Execute(settings, library + "/items", HttpMethod.Post, new JArray(items), libraryVersion);
            }
            catch (HttpException e) when (e.Response.StatusCode == HttpStatusCode.PreconditionFailed)
            {
                return null;
            }

            var answer = Parse<JObject>(response);
            var result = new ZoteroCreated { Version = Version(response) };

            for (var i = 0; i < items.Count; i++)
            {
                var key = answer["successful"]?[i.ToString()]?.Value<string>("key");

                if (key != null)
                {
                    result.Keys[i] = key;
                }
                else
                {
                    result.Refused[i] = answer["failed"]?[i.ToString()]?.Value<string>("message") ?? "no reason given";
                }
            }

            return result;
        }

        public bool Update(ZoteroSettings settings, string library, string key, JObject changes, int itemVersion)
        {
            try
            {
                Execute(settings, $"{library}/items/{key}", HttpMethod.Patch, changes, itemVersion);
                return true;
            }
            catch (HttpException e) when (e.Response.StatusCode == HttpStatusCode.PreconditionFailed)
            {
                return false;
            }
        }

        private IEnumerable<ZoteroLibrary> GetCollections(ZoteroSettings settings, string library, string libraryName)
        {
            var collections = GetPages(settings, library + "/collections").Items.Select(c => (JObject)c["data"]).ToDictionary(c => c.Value<string>("key"));

            // With the collections it is in: "My Library / Thesis / Chapter 2"
            string Name(JObject collection, int depth)
            {
                var parent = collections.GetValueOrDefault(collection["parentCollection"]?.ToString() ?? string.Empty);

                return (parent == null || depth > 20 ? libraryName : Name(parent, depth + 1)) + " / " + collection.Value<string>("name");
            }

            return collections.Values
                .Select(c => new ZoteroLibrary($"{library}/{c.Value<string>("key")}", Name(c, 0)))
                .OrderBy(c => c.Name, StringComparer.InvariantCultureIgnoreCase)
                .ToList();
        }

        private (List<JObject> Items, int Version) GetPages(ZoteroSettings settings, string path, params (string Name, object Value)[] query)
        {
            var items = new List<JObject>();
            int? version = null;

            while (true)
            {
                var page = Execute(settings, path, query: query.Append(("limit", PageSize)).Append(("start", items.Count)).ToArray());
                var found = Parse<List<JObject>>(page);
                items.AddRange(found);

                // The first page's, so that what changes in between is asked for again next time
                version ??= Version(page);

                if (!found.Any() || !int.TryParse(page.Headers.GetSingleValue("Total-Results"), out var total) || items.Count >= total)
                {
                    return (items, version.Value);
                }
            }
        }

        private HttpResponse Execute(ZoteroSettings settings, string path, HttpMethod method = null, JToken body = null, int? version = null, params (string Name, object Value)[] query)
        {
            var builder = new HttpRequestBuilder(settings.BaseUrl).Resource(path)
                .SetHeader("Zotero-API-Version", "3")
                .SetHeader("Zotero-API-Key", settings.ApiKey)
                .Accept(HttpAccept.Json);

            foreach (var (name, value) in query)
            {
                builder.AddQueryParam(name, value);
            }

            var request = builder.Build();
            request.Method = method ?? HttpMethod.Get;

            // The key must not follow a redirect to somewhere else
            request.AllowAutoRedirect = false;

            if (body != null)
            {
                request.Headers.ContentType = "application/json";
                request.SetContent(body.ToString(Formatting.None));
            }

            if (version != null)
            {
                request.Headers.Set("If-Unmodified-Since-Version", version.ToString());
            }

            WaitIfAsked();

            try
            {
                var response = _httpClient.Execute(Limits, request);

                // Zotero can ask for a pause in any answer
                if (int.TryParse(response.Headers.GetSingleValue("Backoff"), out var seconds))
                {
                    _waitUntil = DateTime.UtcNow.AddSeconds(seconds);
                }

                return response;
            }
            catch (HttpException e) when (e.Response.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.Unauthorized)
            {
                throw new ZoteroException("Zotero refused the API key, or the key may not use this library", e);
            }
        }

        private void WaitIfAsked()
        {
            var wait = _waitUntil - DateTime.UtcNow;

            if (wait > Limits.MaxRetryWait)
            {
                throw new ZoteroException("Zotero asked Scholarr to wait until {0:u}", _waitUntil);
            }

            if (wait > TimeSpan.Zero)
            {
                Sleep(wait);
            }
        }

        private static int Version(HttpResponse response)
        {
            return int.TryParse(response.Headers.GetSingleValue("Last-Modified-Version"), out var version) ? version : 0;
        }

        private static T Parse<T>(HttpResponse response)
        {
            try
            {
                return JsonConvert.DeserializeObject<T>(response.Content) ?? throw new ZoteroException("Zotero sent an empty answer");
            }
            catch (JsonException e)
            {
                throw new ZoteroException("Zotero sent an answer that Scholarr can't read", e);
            }
        }
    }
}
