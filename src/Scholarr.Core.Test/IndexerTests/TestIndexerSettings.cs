using System;
using Scholarr.Core.Indexers;
using Scholarr.Core.Validation;

namespace Scholarr.Core.Test.IndexerTests
{
    public class TestIndexerSettings : IIndexerSettings
    {
        public NzbDroneValidationResult Validate()
        {
            throw new NotImplementedException();
        }

        public string BaseUrl { get; set; }
        public int? EarlyReleaseLimit { get; set; }
    }
}
