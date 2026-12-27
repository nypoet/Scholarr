using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using Scholarr.Common.EnvironmentInfo;
using Scholarr.Common.Extensions;
using Scholarr.Common.Http;
using Scholarr.Core.Configuration;

namespace Scholarr.Core.MetadataSource.OpenAlex
{
    public interface IOpenAlexProxy
    {
        AuthorResource GetResearcher(string id);
        List<AuthorResource> SearchResearchers(string query, int perPage = 10);
        ListResource<WorkResource> GetWorksByResearcher(string researcherId, string cursor = "*", int perPage = 200);
        WorkResource GetWork(string id);
        List<WorkResource> SearchWorks(string query, int perPage = 10);
        List<WorkResource> GetWorksByDoi(IEnumerable<string> dois);
        ListResource<WorkResource> FindWorks(string filter, string search, string cursor, int perPage);
        List<NamedResource> FindByName(string kind, string name);
    }

    // The OpenAlex API (https://docs.openalex.org). Every call goes through ProviderHttpClient,
    // which keeps to the shared rate limit, retries politely and pauses on budget exhaustion.
    public class OpenAlexProxy : IOpenAlexProxy
    {
        public const string BaseUrl = "https://api.openalex.org";
        public const int MaxDoisPerCall = 100;

        // OpenAlex allows 10 requests a second; stay below it, across the whole app
        public static readonly ProviderLimits Limits = new ("OpenAlex", TimeSpan.FromMilliseconds(125));

        private static readonly JsonSerializerSettings SerializerSettings = new ()
        {
            ContractResolver = new DefaultContractResolver { NamingStrategy = new SnakeCaseNamingStrategy() },
            MissingMemberHandling = MissingMemberHandling.Ignore,
            NullValueHandling = NullValueHandling.Ignore
        };

        private readonly IProviderHttpClient _httpClient;
        private readonly IConfigFileProvider _configFileProvider;
        private readonly IOpenAlexBudget _budget;

        public OpenAlexProxy(IProviderHttpClient httpClient, IConfigFileProvider configFileProvider, IOpenAlexBudget budget)
        {
            _httpClient = httpClient;
            _configFileProvider = configFileProvider;
            _budget = budget;
        }

        // "A5066728260", an OpenAlex URL, or "orcid:0000-0002-0140-7641"
        public AuthorResource GetResearcher(string id)
        {
            return GetOrNull<AuthorResource>($"authors/{ShortId(id)}");
        }

        public List<AuthorResource> SearchResearchers(string query, int perPage = 10)
        {
            return Get<ListResource<AuthorResource>>("authors", ("search", query), ("per_page", perPage)).Results;
        }

        // One page of an author's works, newest first; pass the returned Meta.NextCursor to get the next page
        public ListResource<WorkResource> GetWorksByResearcher(string researcherId, string cursor = "*", int perPage = 200)
        {
            return Get<ListResource<WorkResource>>("works",
                ("filter", $"author.id:{ShortId(researcherId)}"),
                ("sort", "publication_date:desc"),
                ("per_page", perPage),
                ("cursor", cursor));
        }

        // "W2105876213", an OpenAlex URL, or "doi:10.1109/tit.2005.862083"
        public WorkResource GetWork(string id)
        {
            return GetOrNull<WorkResource>($"works/{ShortId(id)}");
        }

        public List<WorkResource> SearchWorks(string query, int perPage = 10)
        {
            return Get<ListResource<WorkResource>>("works", ("search", query), ("per_page", perPage)).Results;
        }

        public List<WorkResource> GetWorksByDoi(IEnumerable<string> dois)
        {
            var bare = dois.Select(BareDoi).Where(d => d.IsNotNullOrWhiteSpace()).Distinct().ToList();
            var results = new List<WorkResource>();

            foreach (var batch in bare.Chunk(MaxDoisPerCall))
            {
                results.AddRange(Get<ListResource<WorkResource>>("works",
                    ("filter", "doi:" + string.Join("|", batch)),
                    ("per_page", batch.Length)).Results);
            }

            return results;
        }

        // One page of the works that match a search, newest first, with only what an import list needs (#102)
        public ListResource<WorkResource> FindWorks(string filter, string search, string cursor, int perPage)
        {
            var query = new List<(string Key, object Value)>
            {
                ("filter", filter),
                ("select", "id,title,authorships"),
                ("sort", "publication_date:desc"),
                ("per_page", perPage),
                ("cursor", cursor)
            };

            if (search.IsNotNullOrWhiteSpace())
            {
                query.Add(("search", search));
            }

            return Get<ListResource<WorkResource>>("works", query.ToArray());
        }

        // "sources" (journals, conferences and repositories) or "institutions", best match first
        public List<NamedResource> FindByName(string kind, string name)
        {
            return Get<ListResource<NamedResource>>(kind, ("search", name), ("select", "id,display_name"), ("per_page", 5)).Results ?? new List<NamedResource>();
        }

        public static string ShortId(string id)
        {
            return id?.Trim().Replace("https://openalex.org/", string.Empty);
        }

        public static string BareDoi(string doi)
        {
            return doi?.Trim().ToLowerInvariant().Replace("https://doi.org/", string.Empty).Replace("doi:", string.Empty);
        }

        private T GetOrNull<T>(string path)
            where T : class
        {
            try
            {
                return Get<T>(path);
            }
            catch (HttpException ex) when (ex.Response.StatusCode == HttpStatusCode.NotFound)
            {
                return null;
            }
        }

        private T Get<T>(string path, params (string Key, object Value)[] query)
        {
            var key = _configFileProvider.OpenAlexApiKey;

            if (key.IsNullOrWhiteSpace())
            {
                throw new MetadataProviderException("No OpenAlex API key is configured");
            }

            // Past the free budget only as far as today's prepaid cap allows (#79)
            if (_budget.MetadataPaused)
            {
                throw new MetadataProviderException("Today's OpenAlex budget is used up; requests resume at {0:u}", _budget.Current.ResetsAt);
            }

            var builder = new HttpRequestBuilder($"{BaseUrl}/{path}")
                .Accept(HttpAccept.Json)
                .SetHeader("User-Agent", UserAgent(_configFileProvider.MetadataContactEmail));

            foreach (var (name, value) in query)
            {
                builder.AddQueryParam(name, value);
            }

            builder.AddQueryParam("api_key", key);

            var response = _httpClient.Execute(Limits, builder.Build());
            _budget.Update(response.Headers);

            return Deserialize<T>(response.Content);
        }

        public static T Deserialize<T>(string json)
        {
            return JsonConvert.DeserializeObject<T>(json, SerializerSettings);
        }

        // Scholarr/<version> (+<repo>; mailto:<contact>), as metadata providers ask
        public static string UserAgent(string contactEmail)
        {
            var contact = contactEmail.IsNotNullOrWhiteSpace() ? $"; mailto:{contactEmail.Trim()}" : string.Empty;

            return $"{BuildInfo.AppName}/{BuildInfo.Version} (+{BuildInfo.RepositoryUrl}{contact})";
        }
    }
}
