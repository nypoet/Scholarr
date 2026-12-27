using System;
using Scholarr.Common.EnvironmentInfo;
using Scholarr.Common.Http;
using Scholarr.Core.Datastore;

namespace Scholarr.Core.HealthCheck
{
    public class HealthCheck : ModelBase
    {
        public Type Source { get; set; }
        public HealthCheckResult Type { get; set; }
        public string Message { get; set; }

        // The problem's entry on the wiki's Health warnings page (docs/wiki/Health-warnings.md), e.g. "permissions-error"
        public string WikiFragment { get; set; }

        public HttpUri WikiUrl => WikiFragment == null ? null : new HttpUri($"{BuildInfo.RepositoryUrl}/wiki/Health-warnings#{WikiFragment}");

        public HealthCheck()
        {
        }

        public HealthCheck(Type source)
        {
            Source = source;
            Type = HealthCheckResult.Ok;
        }

        public HealthCheck(Type source, HealthCheckResult type, string message, string wikiFragment)
        {
            Source = source;
            Type = type;
            Message = message;
            WikiFragment = wikiFragment.TrimStart('#');
        }
    }

    public enum HealthCheckResult
    {
        Ok = 0,
        Notice = 1,
        Warning = 2,
        Error = 3
    }
}
