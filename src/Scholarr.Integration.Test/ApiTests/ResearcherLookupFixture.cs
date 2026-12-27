using FluentAssertions;
using NUnit.Framework;

namespace Scholarr.Integration.Test.ApiTests
{
    [TestFixture]
    [Ignore("Waiting for metadata to be back again", Until = "2026-01-15 00:00:00Z")]
    public class ResearcherLookupFixture : IntegrationTest
    {
        [TestCase("Robert Harris", "Robert Harris")]
        [TestCase("Philip W. Errington", "Philip W. Errington")]
        public void lookup_new_researcher_by_name(string term, string name)
        {
            var researcher = Researcher.Lookup(term);

            researcher.Should().NotBeEmpty();
            researcher.Should().Contain(c => c.AuthorName == name);
        }

        [Test]
        public void lookup_new_researcher_by_goodreads_work_id()
        {
            var researcher = Researcher.Lookup("edition:2");

            researcher.Should().NotBeEmpty();
            researcher.Should().Contain(c => c.AuthorName == "J.K. Rowling");
        }
    }
}
