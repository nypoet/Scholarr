using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Scholarr.Common.Http;

namespace Scholarr.Core.Notifications.Paperless
{
    public interface IPaperlessProxy
    {
        // What the key's user may do, such as "add_document"
        List<string> GetRights(PaperlessSettings settings);

        // The ID of a "correspondents", "document_types" or "tags" entry, which is made if it doesn't exist
        int FindOrAdd(PaperlessSettings settings, string kind, string name);

        // Made as a link if it doesn't exist. Type is Paperless's data_type
        (int Id, string Type) FindOrAddField(PaperlessSettings settings, string name);

        // The document that has exactly this file, by one of its checksums
        int? FindByChecksum(PaperlessSettings settings, params string[] checksums);
        bool Exists(PaperlessSettings settings, int documentId);

        // Gives back the ID of the task that reads the file
        string Upload(PaperlessSettings settings, PaperlessUpload upload);

        // Since 3.0 a document can have several versions of its file
        bool HasVersions(PaperlessSettings settings);

        // Gives back the ID of the task too
        string UploadVersion(PaperlessSettings settings, int documentId, string fileName, byte[] content, string label);

        // Null when Paperless has forgotten the task
        PaperlessTask GetTask(PaperlessSettings settings, string taskId);
    }

    public class PaperlessUpload
    {
        public string FileName { get; set; }
        public byte[] Content { get; set; }
        public string Title { get; set; }
        public DateTime? Date { get; set; }
        public int? Correspondent { get; set; }
        public int? DocumentType { get; set; }
        public int? Tag { get; set; }
        public Dictionary<int, string> Fields { get; } = new ();
    }

    public class PaperlessTask
    {
        public bool IsDone { get; set; }

        // Also for a file that Paperless refused because it has it already
        public int? DocumentId { get; set; }
        public string Message { get; set; }
    }

    // https://docs.paperless-ngx.com/api/
    public class PaperlessProxy : IPaperlessProxy
    {
        // An import waits for it
        private static readonly TimeSpan AnswerTimeout = TimeSpan.FromSeconds(20);

        private readonly IHttpClient _httpClient;

        public PaperlessProxy(IHttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public List<string> GetRights(PaperlessSettings settings)
        {
            return Get<JObject>(settings, "ui_settings/")["permissions"]?.Values<string>().ToList() ?? new List<string>();
        }

        public int FindOrAdd(PaperlessSettings settings, string kind, string name)
        {
            // 0: Paperless doesn't give it to other documents by itself
            return (FindByName(settings, kind, name) ?? Add(settings, kind, new JObject { ["name"] = name, ["matching_algorithm"] = 0 })).Value<int>("id");
        }

        public (int Id, string Type) FindOrAddField(PaperlessSettings settings, string name)
        {
            var field = FindByName(settings, "custom_fields", name) ?? Add(settings, "custom_fields", new JObject { ["name"] = name, ["data_type"] = "url" });

            return (field.Value<int>("id"), field.Value<string>("data_type"));
        }

        public int? FindByChecksum(PaperlessSettings settings, params string[] checksums)
        {
            return checksums
                .Select(c => Results(Get<JToken>(settings, "documents/", ("checksum__iexact", c), ("fields", "id"))).FirstOrDefault()?.Value<int>("id"))
                .FirstOrDefault(id => id != null);
        }

        public bool Exists(PaperlessSettings settings, int documentId)
        {
            return Results(Get<JToken>(settings, "documents/", ("id__in", documentId), ("fields", "id"))).Any();
        }

        public string Upload(PaperlessSettings settings, PaperlessUpload upload)
        {
            var builder = Request(settings, "documents/post_document/").Post()
                .AddFormUpload("document", upload.FileName, upload.Content, "application/pdf")
                .AddFormParameter("title", upload.Title);

            void AddIfSet(string name, object value)
            {
                if (value != null)
                {
                    builder.AddFormParameter(name, value);
                }
            }

            // Midday, so that it is the same day whatever time zone Paperless is in
            AddIfSet("created", upload.Date?.ToString("yyyy-MM-dd'T'12:00:00"));
            AddIfSet("correspondent", upload.Correspondent);
            AddIfSet("document_type", upload.DocumentType);
            AddIfSet("tags", upload.Tag);

            if (upload.Fields.Any())
            {
                builder.AddFormParameter("custom_fields", JsonConvert.SerializeObject(upload.Fields));
            }

            return Parse<string>(Execute(builder.Build()));
        }

        public bool HasVersions(PaperlessSettings settings)
        {
            var request = Request(settings, "ui_settings/").Build();
            request.RequestTimeout = AnswerTimeout;

            return int.TryParse(Execute(request).Headers.GetSingleValue("X-Version")?.TrimStart('v').Split('.')[0], out var major) && major >= 3;
        }

        public string UploadVersion(PaperlessSettings settings, int documentId, string fileName, byte[] content, string label)
        {
            return Parse<string>(Execute(Request(settings, $"documents/{documentId}/update_version/").Post()
                .AddFormUpload("document", fileName, content, "application/pdf")
                .AddFormParameter("version_label", label)
                .Build()));
        }

        public PaperlessTask GetTask(PaperlessSettings settings, string taskId)
        {
            var task = Results(Get<JToken>(settings, "tasks/", ("task_id", taskId))).FirstOrDefault();

            if (task == null)
            {
                return null;
            }

            var duplicate = (task["duplicate_documents"] as JArray)?.FirstOrDefault()?.Value<int?>("id");

            return new PaperlessTask
            {
                IsDone = task.Value<string>("status") is "SUCCESS" or "FAILURE" or "REVOKED",
                DocumentId = task.Value<int?>("related_document") ?? duplicate,
                Message = task.Value<string>("result")
            };
        }

        private JToken FindByName(PaperlessSettings settings, string kind, string name)
        {
            return Results(Get<JToken>(settings, kind + "/", ("name__iexact", name))).FirstOrDefault();
        }

        private JToken Add(PaperlessSettings settings, string kind, JObject body)
        {
            var request = Request(settings, kind + "/").Build();
            request.Method = HttpMethod.Post;
            request.Headers.ContentType = "application/json";
            request.SetContent(body.ToString(Formatting.None));

            return Parse<JObject>(Execute(request));
        }

        private T Get<T>(PaperlessSettings settings, string path, params (string Name, object Value)[] query)
        {
            var builder = Request(settings, path);

            foreach (var (name, value) in query)
            {
                builder.AddQueryParam(name, value);
            }

            var request = builder.Build();

            request.RequestTimeout = AnswerTimeout;

            return Parse<T>(Execute(request));
        }

        // Lists come in pages, but not all of them
        private static IEnumerable<JToken> Results(JToken answer)
        {
            return answer is JArray ? answer : answer["results"] ?? Enumerable.Empty<JToken>();
        }

        private static HttpRequestBuilder Request(PaperlessSettings settings, string path)
        {
            // Version 9 is understood by Paperless 2.16 and newer
            return new HttpRequestBuilder(settings.BaseUrl.TrimEnd('/')).Resource("api/" + path)
                .SetHeader("Authorization", "Token " + settings.ApiKey)
                .SetHeader("Accept", "application/json; version=9");
        }

        private HttpResponse Execute(HttpRequest request)
        {
            // The key must not follow a redirect to somewhere else
            request.AllowAutoRedirect = false;

            HttpResponse response;

            try
            {
                response = _httpClient.Execute(request);
            }
            catch (HttpException e)
            {
                throw new PaperlessException(Reason(e.Response), e);
            }

            if (response.HasHttpRedirect)
            {
                throw new PaperlessException("Paperless-ngx is at another address. Copy it from your browser, including http or https");
            }

            return response;
        }

        private static string Reason(HttpResponse response)
        {
            return response.StatusCode switch
            {
                HttpStatusCode.Unauthorized => "Paperless-ngx refused the API token",
                HttpStatusCode.Forbidden => "The token's user may not do this in Paperless-ngx",
                HttpStatusCode.NotFound => "Paperless-ngx was not found at this address",
                HttpStatusCode.NotAcceptable => "This version of Paperless-ngx is too old. Scholarr needs 2.16 or newer",
                HttpStatusCode.RequestEntityTooLarge => "The file is too large for Paperless-ngx or the proxy in front of it",
                _ => $"Paperless-ngx answered with an error ({(int)response.StatusCode})"
            };
        }

        private static T Parse<T>(HttpResponse response)
        {
            try
            {
                return JsonConvert.DeserializeObject<T>(response.Content) ?? throw new PaperlessException("Paperless-ngx sent an empty answer");
            }
            catch (JsonException e)
            {
                throw new PaperlessException("The answer isn't from Paperless-ngx. Check the address", e);
            }
        }
    }
}
