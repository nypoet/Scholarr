using System.Collections.Generic;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using Scholarr.Core.Books;
using Scholarr.Core.Test.Framework;

namespace Scholarr.Core.Test.MusicTests.AuthorServiceTests
{
    [TestFixture]

    public class FindByNameInexactFixture : CoreTest<ResearcherService>
    {
        private List<Researcher> _researchers;

        private Researcher CreateResearcher(string name)
        {
            return Builder<Researcher>.CreateNew()
                .With(a => a.Name = name)
                .With(a => a.CleanName = Parser.Parser.CleanResearcherName(name))
                .With(a => a.ForeignResearcherId = name)
                .BuildNew();
        }

        [SetUp]
        public void Setup()
        {
            _researchers = new List<Researcher>();
            _researchers.Add(CreateResearcher("The Black Eyed Peas"));
            _researchers.Add(CreateResearcher("The Black Keys"));

            Mocker.GetMock<IResearcherRepository>()
                .Setup(s => s.All())
                .Returns(_researchers);
        }

        [TestCase("The Black Eyd Peas", "The Black Eyed Peas")]
        [TestCase("The Black eys", "The Black Keys")]
        public void should_find_researcher_in_db_by_name_inexact(string name, string expected)
        {
            var researcher = Subject.FindByNameInexact(name);

            researcher.Should().NotBeNull();
            researcher.Name.Should().Be(expected);
        }

        [TestCase("The Black Peas")]
        public void should_not_find_researcher_in_db_by_ambiguous_name(string name)
        {
            var researcher = Subject.FindByNameInexact(name);

            researcher.Should().BeNull();
        }
    }
}
