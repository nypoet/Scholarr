using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text.RegularExpressions;
using Newtonsoft.Json;
using Scholarr.Common.Cache;
using Scholarr.Common.EnvironmentInfo;
using Scholarr.Common.Extensions;
using Scholarr.Common.Http;

namespace Scholarr.Core.Update
{
    public interface IUpdatePackageProvider
    {
        // Newest first
        List<UpdatePackage> GetReleases();
    }

    // Reads Scholarr's releases on GitHub (#163). They are announced only: nothing here can be installed.
    public class UpdatePackageProvider : IUpdatePackageProvider
    {
        private const string ReleasesUrl = "https://api.github.com/repos/nypoet/Scholarr/releases";

        private static readonly Regex Bullet = new (@"^\s*[-*]\s+(?<text>.+)$", RegexOptions.Compiled);

        private readonly IHttpClient _httpClient;
        private readonly ICached<List<UpdatePackage>> _releases;
        private readonly ICached<Exception> _failure;

        public UpdatePackageProvider(IHttpClient httpClient, ICacheManager cacheManager)
        {
            _httpClient = httpClient;
            _releases = cacheManager.GetCache<List<UpdatePackage>>(GetType(), "releases");
            _failure = cacheManager.GetCache<Exception>(GetType(), "failure");
        }

        public List<UpdatePackage> GetReleases()
        {
            // Just under a day, so that the daily check asks again
            return _releases.Get("github", Fetch, TimeSpan.FromHours(23));
        }

        private List<UpdatePackage> Fetch()
        {
            // Several pages and checks ask, so not each of them should wait when GitHub is away
            var earlier = _failure.Find("github");

            if (earlier != null)
            {
                throw earlier;
            }

            try
            {
                var request = new HttpRequestBuilder(ReleasesUrl)
                    .AddQueryParam("per_page", 20)
                    .SetHeader("Accept", "application/vnd.github+json")
                    .Build();

                // Leaves out the operating system
                request.UseSimplifiedUserAgent = true;
                request.RequestTimeout = TimeSpan.FromSeconds(20);

                var response = _httpClient.Get(request);

                if (response.StatusCode != HttpStatusCode.OK)
                {
                    throw new HttpException(response);
                }

                return JsonConvert.DeserializeObject<List<GitHubRelease>>(response.Content)
                    .Where(r => !r.Draft && !r.Prerelease)
                    .Select(ToPackage)
                    .Where(p => p != null)
                    .OrderByDescending(p => p.Version)
                    .ToList();
            }
            catch (Exception e)
            {
                _failure.Set("github", e, TimeSpan.FromMinutes(15));
                throw;
            }
        }

        private static UpdatePackage ToPackage(GitHubRelease release)
        {
            if (!Version.TryParse(release.Tag?.TrimStart('v'), out var version))
            {
                return null;
            }

            return new UpdatePackage
            {
                // v0.1.0 is 0.1.0.0 in the program itself
                Version = new Version(version.Major, version.Minor, Math.Max(version.Build, 0), Math.Max(version.Revision, 0)),
                ReleaseDate = release.PublishedAt ?? release.CreatedAt,
                SourceDate = release.CreatedAt,
                Url = BuildInfo.RepositoryUrl + "/releases/tag/" + Uri.EscapeDataString(release.Tag),
                Branch = "master",
                Changes = Changes(release.Body)
            };
        }

        // The bullets in the release notes, with those under a heading such as "Fixes" apart
        private static UpdateChanges Changes(string notes)
        {
            var changes = new UpdateChanges();
            var isFixes = false;

            foreach (var line in (notes ?? string.Empty).Split('\n').Select(l => l.TrimEnd()))
            {
                if (line.StartsWith("#"))
                {
                    isFixes = line.ContainsIgnoreCase("fix");
                }
                else if (Bullet.Match(line) is { Success: true } match)
                {
                    (isFixes ? changes.Fixed : changes.New).Add(match.Groups["text"].Value);
                }
            }

            return changes.New.Any() || changes.Fixed.Any() ? changes : null;
        }

        private class GitHubRelease
        {
            [JsonProperty("tag_name")]
            public string Tag { get; set; }

            public string Body { get; set; }
            public bool Draft { get; set; }
            public bool Prerelease { get; set; }

            [JsonProperty("published_at")]
            public DateTime? PublishedAt { get; set; }

            // Of the commit that was released, not of the release
            [JsonProperty("created_at")]
            public DateTime CreatedAt { get; set; }
        }
    }
}
