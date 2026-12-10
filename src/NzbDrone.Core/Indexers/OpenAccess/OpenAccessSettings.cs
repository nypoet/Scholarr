using NzbDrone.Core.Validation;

namespace NzbDrone.Core.Indexers.OpenAccess
{
    // The Open Access indexer reads only Scholarr's own database, so it has nothing to configure
    public class OpenAccessSettings : IIndexerSettings
    {
        public string BaseUrl { get; set; }

        public int? EarlyReleaseLimit { get; set; }

        public NzbDroneValidationResult Validate()
        {
            return new NzbDroneValidationResult();
        }
    }
}
