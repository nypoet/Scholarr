using FluentAssertions;
using NUnit.Framework;
using Scholarr.Core.Test.Framework;
using Scholarr.Core.ThingiProvider;

namespace Scholarr.Core.Test.ThingiProviderTests
{
    [TestFixture]
    public class NullConfigFixture : CoreTest<NullConfig>
    {
        [Test]
        public void should_be_valid()
        {
            Subject.Validate().IsValid.Should().BeTrue();
        }
    }
}
