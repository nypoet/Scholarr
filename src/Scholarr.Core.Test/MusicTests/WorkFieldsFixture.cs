using System;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using Scholarr.Core.Books;
using Scholarr.Core.Test.Framework;

namespace Scholarr.Core.Test.BookTests
{
    [TestFixture]
    public class WorkFieldsFixture : CoreTest
    {
        private Researcher _author;
        private Work _work;
        private WorkVersion _workVersion;

        [SetUp]
        public void Setup()
        {
            var metadata = new ResearcherMetadata { Name = "Thaier S. Hayajneh", NameLastFirst = "Hayajneh, Thaier S." };

            _author = Builder<Researcher>.CreateNew()
                .With(a => a.Name = metadata.Name)
                .With(a => a.Metadata = metadata)
                .Build();

            _work = Builder<Work>.CreateNew()
                .With(b => b.Title = "Healthcare Blockchain System Using Smart Contracts for Secure Automated Remote Patient Monitoring")
                .With(b => b.ForeignWorkId = "W2805383889")
                .With(b => b.ReleaseDate = new DateTime(2018, 6, 6))
                .With(b => b.Doi = "10.1007/s10916-018-0982-x")
                .With(b => b.ArxivId = "hep-th/9901001")
                .With(b => b.WorkType = "article")
                .With(b => b.VenueName = "Journal of Medical Systems")
                .Build();

            _workVersion = Builder<WorkVersion>.CreateNew()
                .With(e => e.Title = _work.Title)
                .With(e => e.ReleaseDate = new DateTime(2019, 1, 1))
                .With(e => e.Work = _work)
                .Build();
        }

        [Test]
        public void should_keep_raw_values_for_citations()
        {
            var fields = WorkFields.From(_author, _workVersion);

            fields.Title.Should().Be(_work.Title);
            fields.TitleShort.Should().Be("Healthcare Blockchain System Using Smart Contracts");
            fields.IssuedYear.Should().Be(2018);
            fields.Doi.Should().Be("10.1007/s10916-018-0982-x");
            fields.ArxivId.Should().Be("hep-th/9901001");
            fields.Type.Should().Be("article");
            fields.ContainerTitle.Should().Be("Journal of Medical Systems");
            fields.OpenAlexId.Should().Be("W2805383889");
            fields.ResearcherName.Should().Be("Thaier S. Hayajneh");
            fields.ResearcherLastName.Should().Be("Hayajneh");
        }

        [Test]
        public void issued_year_should_fall_back_to_the_version_date_then_null()
        {
            _work.ReleaseDate = null;
            WorkFields.From(_author, _workVersion).IssuedYear.Should().Be(2019);

            _workVersion.ReleaseDate = null;
            WorkFields.From(_author, _workVersion).IssuedYear.Should().BeNull();
        }

        [TestCase("Does One Have to be a Genius to Do Maths? A Talk", "Does One Have to be a Genius to Do Maths")]
        [TestCase("MalScore: A Quality Assessment Framework", "MalScore")]
        [TestCase("Short title", "Short title")]
        [TestCase("Security Risks and Privacy Challenges of Large Language Models in Enterprise Environments", "Security Risks and Privacy Challenges of Large")]
        [TestCase("Supercalifragilisticexpialidocious-and-even-longer-hyphenated-compound", "Supercalifragilisticexpialidocious-and-even-longer")]
        public void short_title_should_drop_the_subtitle_and_cut_at_a_word(string title, string expected)
        {
            WorkFields.ShortTitle(title).Should().Be(expected);
            expected.Length.Should().BeLessOrEqualTo(50);
        }

        [Test]
        public void last_name_should_fall_back_to_the_name_without_sort_name()
        {
            _author.Metadata.Value.NameLastFirst = null;

            WorkFields.LastName(_author).Should().Be("Hayajneh");
        }
    }
}
