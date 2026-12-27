using System;
using System.Collections.Generic;
using System.Linq;
using Scholarr.Common.Http;
using Scholarr.Core.IndexerSearch.Definitions;

namespace Scholarr.Core.Indexers.FileList
{
    public class FileListRequestGenerator : IIndexerRequestGenerator
    {
        public FileListSettings Settings { get; set; }

        public virtual IndexerPageableRequestChain GetRecentRequests()
        {
            var pageableRequests = new IndexerPageableRequestChain();

            pageableRequests.Add(GetRequest("latest-torrents", Settings.Categories, ""));

            return pageableRequests;
        }

        public IndexerPageableRequestChain GetSearchRequests(WorkSearchCriteria searchCriteria)
        {
            var pageableRequests = new IndexerPageableRequestChain();

            var researcherQuery = searchCriteria.ResearcherQuery.Replace("+", " ").Trim();
            var workQuery = searchCriteria.WorkQuery.Replace("+", " ").Trim();

            pageableRequests.Add(GetRequest("search-torrents", Settings.Categories, string.Format("&type=name&query={0}+{1}", Uri.EscapeDataString(researcherQuery), Uri.EscapeDataString(workQuery))));
            pageableRequests.Add(GetRequest("search-torrents", Settings.Categories, string.Format("&type=name&query={0}+{1}", Uri.EscapeDataString(workQuery), Uri.EscapeDataString(researcherQuery))));

            return pageableRequests;
        }

        public IndexerPageableRequestChain GetSearchRequests(ResearcherSearchCriteria searchCriteria)
        {
            var pageableRequests = new IndexerPageableRequestChain();

            var researcherQuery = searchCriteria.ResearcherQuery.Replace("+", " ").Trim();

            pageableRequests.Add(GetRequest("search-torrents", Settings.Categories, string.Format("&type=name&query={0}", Uri.EscapeDataString(researcherQuery))));

            return pageableRequests;
        }

        private IEnumerable<IndexerRequest> GetRequest(string searchType, IEnumerable<int> categories, string parameters)
        {
            var categoriesQuery = string.Join(",", categories.Distinct());

            var baseUrl = string.Format("{0}/api.php?action={1}&category={2}{3}", Settings.BaseUrl.TrimEnd('/'), searchType, categoriesQuery, parameters);

            var request = new IndexerRequest(baseUrl, HttpAccept.Json);
            request.HttpRequest.Credentials = new BasicNetworkCredential(Settings.Username.Trim(), Settings.Passkey.Trim());

            yield return request;
        }
    }
}
