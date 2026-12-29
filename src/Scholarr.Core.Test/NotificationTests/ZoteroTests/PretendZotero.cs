using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using Newtonsoft.Json.Linq;
using Scholarr.Common.Http;
using Scholarr.Core.MetadataSource;

namespace Scholarr.Core.Test.NotificationTests.ZoteroTests
{
    // Behaves like Zotero's web API where Scholarr uses it: versions, pages, and refusing unknown
    // fields. Files/Zotero/fields.json has the fields api.zotero.org/items/new gives for each type.
    public class PretendZotero : IProviderHttpClient
    {
        private readonly JObject _fields = JObject.Parse(File.ReadAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Files", "Zotero", "fields.json")));

        public Dictionary<string, JObject> Items { get; } = new ();
        public List<JObject> Collections { get; } = new ();
        public List<string> Requests { get; } = new ();
        public int Version { get; set; } = 10;
        public bool MayWrite { get; set; } = true;
        public int? Backoff { get; set; }

        // Runs before a request is answered, for what somebody else does at that moment
        public Action<HttpRequest> Before { get; set; } = _ => { };

        public JObject Add(string type, params (string Name, JToken Value)[] values)
        {
            Version++;
            var data = new JObject { ["key"] = "KEY" + Version, ["version"] = Version, ["itemType"] = type };

            foreach (var name in _fields[type].Values<string>())
            {
                data[name] = string.Empty;
            }

            data["creators"] = new JArray();
            data["collections"] = new JArray();
            data["tags"] = new JArray();
            data["relations"] = new JObject();

            foreach (var (name, value) in values)
            {
                data[name] = data.ContainsKey(name) ? value : throw new InvalidOperationException($"{type} has no field {name}");
            }

            Items.Add(data.Value<string>("key"), data);
            return data;
        }

        public HttpResponse Execute(ProviderLimits limits, HttpRequest request)
        {
            Before(request);

            var path = request.Url.Path.Trim('/');
            var query = request.Url.Query.Split('&').Select(q => q.Split('=')).Where(q => q.Length == 2).ToDictionary(q => q[0], q => q[1]);
            Requests.Add($"{request.Method} {path}");

            if (request.Headers.GetSingleValue("Zotero-API-Key") != "good" || request.Headers.GetSingleValue("Zotero-API-Version") != "3")
            {
                return Answer(request, HttpStatusCode.Forbidden, "Forbidden");
            }

            if (path == "keys/current")
            {
                return Answer(request, HttpStatusCode.OK, new JObject { ["userID"] = 123, ["access"] = new JObject { ["user"] = new JObject { ["library"] = true, ["write"] = MayWrite }, ["groups"] = new JObject { ["45"] = new JObject { ["library"] = true, ["write"] = true } } } });
            }

            if (path == "users/123/groups")
            {
                return Page(request, query, new[] { 45, 46 }.Select(id => new JObject { ["id"] = id, ["data"] = new JObject { ["name"] = "Lab " + id } }));
            }

            if (path.EndsWith("/collections"))
            {
                return Page(request, query, path.StartsWith("users/123/") ? Collections.Select(c => new JObject { ["data"] = c }) : Enumerable.Empty<JObject>());
            }

            if (path.StartsWith("users/123/collections/") && path.EndsWith("/items/top"))
            {
                var collection = path.Split('/')[3];

                return Collections.Any(c => c.Value<string>("key") == collection) ?
                    Page(request, query, Items.Values.Where(i => i["collections"].Values<string>().Contains(collection) && i["deleted"] == null).Select(i => new JObject { ["data"] = i.DeepClone() })) :
                    Answer(request, HttpStatusCode.NotFound, "Collection not found");
            }

            if (path.EndsWith("/items/top"))
            {
                return Page(request, query, Items.Values.Where(i => i.Value<int>("version") > int.Parse(query["since"]) && i["deleted"] == null).Select(i => new JObject { ["data"] = i.DeepClone() }));
            }

            if (query.TryGetValue("itemKey", out var keys))
            {
                return Page(request, new Dictionary<string, string>(query) { ["start"] = "0" }, Uri.UnescapeDataString(keys).Split(',').Where(Items.ContainsKey).Select(k => new JObject { ["data"] = Items[k].DeepClone() }));
            }

            var body = request.ContentData == null ? null : JToken.Parse(Encoding.UTF8.GetString(request.ContentData));
            var since = int.Parse(request.Headers.GetSingleValue("If-Unmodified-Since-Version") ?? "0");

            if (request.Method == HttpMethod.Post)
            {
                if (since < Version)
                {
                    return Answer(request, HttpStatusCode.PreconditionFailed, "Library has been modified");
                }

                var successful = new JObject();
                var failed = new JObject();

                foreach (var (item, place) in body.Cast<JObject>().Select((item, place) => (item, place.ToString())))
                {
                    var unknown = item.Properties().Select(p => p.Name).Except(_fields[item.Value<string>("itemType")].Values<string>()).Except(new[] { "itemType", "creators", "collections", "tags", "relations" }).ToList();

                    if (unknown.Any() || item.Value<string>("title") == "Refuse me")
                    {
                        failed[place] = new JObject { ["code"] = 400, ["message"] = $"'{unknown.FirstOrDefault()}' is not a valid field" };
                        continue;
                    }

                    var added = Add(item.Value<string>("itemType"), item.Properties().Where(p => p.Name != "itemType").Select(p => (p.Name, p.Value)).ToArray());
                    successful[place] = new JObject { ["key"] = added["key"], ["data"] = added.DeepClone() };
                }

                return Answer(request, HttpStatusCode.OK, new JObject { ["successful"] = successful, ["failed"] = failed });
            }

            if (!Items.TryGetValue(path.Split('/').Last(), out var existing))
            {
                return Answer(request, HttpStatusCode.NotFound, "Item does not exist");
            }

            if (since < existing.Value<int>("version"))
            {
                return Answer(request, HttpStatusCode.PreconditionFailed, "Item has been modified");
            }

            existing.Merge(body);
            existing["version"] = ++Version;

            return Answer(request, HttpStatusCode.NoContent, string.Empty);
        }

        private HttpResponse Page(HttpRequest request, Dictionary<string, string> query, IEnumerable<JObject> all)
        {
            var list = all.ToList();
            var response = Answer(request, HttpStatusCode.OK, new JArray(list.Skip(int.Parse(query["start"])).Take(int.Parse(query["limit"]))));
            response.Headers.Set("Total-Results", list.Count.ToString());

            return response;
        }

        private HttpResponse Answer(HttpRequest request, HttpStatusCode status, JToken body)
        {
            var headers = new HttpHeader { { "Last-Modified-Version", Version.ToString() } };

            if (Backoff != null)
            {
                headers.Set("Backoff", Backoff.ToString());
            }

            var response = new HttpResponse(request, headers, body.ToString(), status);

            return (int)status < 400 ? response : throw new HttpException(request, response);
        }
    }
}
