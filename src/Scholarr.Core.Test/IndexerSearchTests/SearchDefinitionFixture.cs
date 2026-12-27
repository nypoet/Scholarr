using FluentAssertions;
using NUnit.Framework;
using Scholarr.Core.Books;
using Scholarr.Core.IndexerSearch.Definitions;
using Scholarr.Core.Test.Framework;

namespace Scholarr.Core.Test.IndexerSearchTests
{
    public class WorkSearchDefinitionFixture : CoreTest<WorkSearchCriteria>
    {
        [TestCase("Mötley Crüe", "Motley+Crue")]
        [TestCase("방탄소년단", "방탄소년단")]
        public void should_replace_some_special_characters_researcher(string researcher, string expected)
        {
            Subject.Researcher = new Researcher { Name = researcher };
            Subject.ResearcherQuery.Should().Be(expected);
        }

        [TestCase("…and Justice for All", "and+Justice+for+All")]
        [TestCase("American III: Solitary Man", "American+III")]
        [TestCase("Sad Clowns & Hillbillies", "Sad+Clowns+Hillbillies")]
        [TestCase("¿Quién sabe?", "Quien+sabe")]
        [TestCase("Seal the Deal & Let’s Boogie", "Seal+the+Deal+Let’s+Boogie")]
        [TestCase("Section.80", "Section+80")]
        public void should_replace_some_special_characters(string work, string expected)
        {
            Subject.Researcher = new Researcher { Name = "Author" };
            Subject.WorkTitle = work;
            Subject.WorkQuery.Should().Be(expected);
        }

        [TestCase("+", "+")]
        public void should_not_replace_some_special_characters_if_result_empty_string(string work, string expected)
        {
            Subject.Researcher = new Researcher { Name = "Author" };
            Subject.WorkTitle = work;
            Subject.WorkQuery.Should().Be(expected);
        }
    }
}
