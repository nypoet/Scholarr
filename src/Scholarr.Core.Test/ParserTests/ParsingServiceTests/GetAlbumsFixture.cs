using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using Scholarr.Core.Books;
using Scholarr.Core.IndexerSearch.Definitions;
using Scholarr.Core.Parser;
using Scholarr.Core.Parser.Model;
using Scholarr.Core.Test.Framework;

namespace Scholarr.Core.Test.ParserTests.ParsingServiceTests
{
    [TestFixture]
    public class GetWorksFixture : CoreTest<ParsingService>
    {
        [Test]
        public void should_not_fail_if_search_criteria_contains_multiple_works_with_the_same_name()
        {
            var researcher = Builder<Researcher>.CreateNew().Build();
            var works = Builder<Work>.CreateListOfSize(2).All().With(x => x.Title = "IdenticalTitle").Build().ToList();
            var criteria = new WorkSearchCriteria
            {
                Researcher = researcher,
                Works = works
            };

            var parsed = new ParsedWorkInfo
            {
                BookTitle = "IdenticalTitle"
            };

            Subject.GetWorks(parsed, researcher, criteria).Should().BeEquivalentTo(new List<Work>());

            Mocker.GetMock<IWorkService>()
                .Verify(s => s.FindByTitle(researcher.ResearcherMetadataId, "IdenticalTitle"), Times.Once());
        }
    }
}
