using NUnit.Framework;
using Scholarr.Core.Profiles.Metadata;
using Scholarr.Core.Test.Framework;

namespace Scholarr.Core.Test.Profiles.Metadata
{
    [TestFixture]
    public class MetadataProfileRepositoryFixture : DbTest<MetadataProfileRepository, MetadataProfile>
    {
        [Test]
        public void should_be_able_to_read_and_write()
        {
            // TODO: restore
        }
    }
}
