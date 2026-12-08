using System;
using System.Net;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Http;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.MetadataSource.OpenAlex;

namespace NzbDrone.Core.MetadataSource.Crossref
{
    public interface ICrossrefProxy
    {
        CrossrefWorkResource GetWork(string doi);
    }

    // The Crossref REST API. Requests carry the contact email (mailto) so they use the polite pool;
    // without one Scholarr does not call Crossref.
    public class CrossrefProxy : ICrossrefProxy
    {
        public const string BaseUrl = "https://api.crossref.org";
        public const string NoContactMessage = "No contact email is configured; Crossref asks for one";

        // Single-record lookups: the polite pool allows 10 a second; stay below it, across the whole app
        public static readonly ProviderLimits Limits = new ("Crossref", TimeSpan.FromMilliseconds(110), 3);

        private static readonly JsonSerializerSettings SerializerSettings = new ()
        {
            ContractResolver = new DefaultContractResolver { NamingStrategy = new KebabCaseNamingStrategy() },
            MissingMemberHandling = MissingMemberHandling.Ignore,
            NullValueHandling = NullValueHandling.Ignore
        };

        private readonly IProviderHttpClient _httpClient;
        private readonly IConfigFileProvider _configFileProvider;

        public CrossrefProxy(IProviderHttpClient httpClient, IConfigFileProvider configFileProvider)
        {
            _httpClient = httpClient;
            _configFileProvider = configFileProvider;
        }

        // "10.1109/TIT.2005.862083", "https://doi.org/..." or "doi:..."; null if Crossref does not know it
        public CrossrefWorkResource GetWork(string doi)
        {
            var contact = _configFileProvider.MetadataContactEmail;

            if (contact.IsNullOrWhiteSpace())
            {
                throw new MetadataProviderException(NoContactMessage);
            }

            var bare = OpenAlexProxy.BareDoi(doi);

            if (bare.IsNullOrWhiteSpace())
            {
                return null;
            }

            var request = new HttpRequestBuilder($"{BaseUrl}/works/{Uri.EscapeDataString(bare)}")
                .Accept(HttpAccept.Json)
                .SetHeader("User-Agent", OpenAlexProxy.UserAgent(contact))
                .AddQueryParam("mailto", contact.Trim())
                .Build();

            try
            {
                return Deserialize<CrossrefResponse<CrossrefWorkResource>>(_httpClient.Execute(Limits, request).Content)?.Message;
            }
            catch (HttpException ex) when (ex.Response.StatusCode == HttpStatusCode.NotFound)
            {
                return null;
            }
        }

        public static T Deserialize<T>(string json)
        {
            return JsonConvert.DeserializeObject<T>(json, SerializerSettings);
        }
    }
}
