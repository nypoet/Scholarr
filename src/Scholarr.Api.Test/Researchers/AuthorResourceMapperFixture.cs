using FluentAssertions;
using NUnit.Framework;
using Scholarr.Api.V1.Author;
using Scholarr.Core.Books;
using Scholarr.Test.Common;

namespace Scholarr.Api.Test.Researchers
{
    [TestFixture]
    public class AuthorResourceMapperFixture : TestBase
    {
        [Test]
        public void should_send_researcher_numbers()
        {
            var resource = new Scholarr.Core.Books.Author { Metadata = new AuthorMetadata { CitationCount = 5319, HIndex = 32, I10Index = 61 } }.ToResource();

            resource.CitationCount.Should().Be(5319);
            resource.HIndex.Should().Be(32);
            resource.I10Index.Should().Be(61);
        }
    }
}
