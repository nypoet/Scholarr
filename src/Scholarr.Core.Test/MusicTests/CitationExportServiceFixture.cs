using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using Scholarr.Common.Serializer;
using Scholarr.Core.Books;
using Scholarr.Core.Books.Citations;
using Scholarr.Core.Test.Framework;

namespace Scholarr.Core.Test.MusicTests
{
    [TestFixture]
    public class CitationExportServiceFixture : CoreTest<CitationExportService>
    {
        private Work _work;

        [SetUp]
        public void Setup()
        {
            _work = new Work
            {
                Id = 5,
                ResearcherMetadataId = 9,
                ForeignWorkId = "W2883391473",
                Citekey = "lonzettaSecurityVulnerabilitiesBluetooth2018",
                Title = "Security Vulnerabilities in <i>Bluetooth</i> <scp>Technology</scp>",
                WorkType = "article",
                VenueName = "Journal of Sensor and Actuator Networks",
                ReleaseDate = new DateTime(2018, 7, 19),
                Volume = "7",
                Issue = "3",
                Pages = "28",
                Doi = "10.3390/jsan7030028"
            };

            Mocker.GetMock<IWorkService>().Setup(s => s.GetWorks(It.IsAny<IEnumerable<int>>())).Returns(() => new List<Work> { _work });
            Mocker.GetMock<IWorkService>().Setup(s => s.GetAllWorks()).Returns(() => new List<Work> { _work, new () { Id = 6, ForeignWorkId = "W6", Title = "Another" } });
            Mocker.GetMock<IResearcherService>().Setup(s => s.GetAllResearchers()).Returns(new List<Researcher> { new () { ResearcherMetadataId = 9, Metadata = new ResearcherMetadata { Name = "Thaier S. Hayajneh" } } });
            GivenAuthors("Angela Lonzetta", "Thaier Hayajneh");
        }

        private void GivenAuthors(params string[] names)
        {
            Mocker.GetMock<IWorkAuthorRepository>().Setup(s => s.GetByWorks(It.IsAny<List<int>>()))
                  .Returns(names.Select((n, i) => new WorkAuthor { WorkId = 5, Position = i + 1, Name = n }).ToList());
        }

        private CslItem Export()
        {
            return Subject.Export(new List<int> { 5 }).Single();
        }

        [Test]
        public void should_export_a_journal_paper()
        {
            STJson.ToJson(Export()).Replace("\r", string.Empty).Replace("\n", string.Empty).Replace(" ", string.Empty).Should().Be(
                "{\"id\":\"lonzettaSecurityVulnerabilitiesBluetooth2018\",\"type\":\"article-journal\",\"citation-key\":\"lonzettaSecurityVulnerabilitiesBluetooth2018\"," +
                "\"title\":\"SecurityVulnerabilitiesin\\u003Ci\\u003EBluetooth\\u003C/i\\u003ETechnology\"," +
                "\"author\":[{\"family\":\"Lonzetta\",\"given\":\"Angela\"},{\"family\":\"Hayajneh\",\"given\":\"Thaier\"}],\"issued\":{\"date-parts\":[[2018,7,19]]}," +
                "\"container-title\":\"JournalofSensorandActuatorNetworks\",\"volume\":\"7\",\"issue\":\"3\",\"page\":\"28\",\"DOI\":\"10.3390/jsan7030028\"}");
        }

        [TestCase("04", "4")]
        [TestCase("10", "10")]
        [TestCase("0", "0")]
        [TestCase("05-06", "05-06")]
        [TestCase("S1", "S1")]
        public void should_leave_out_leading_zeros(string number, string expected)
        {
            _work.Volume = number;
            _work.Issue = number;

            Export().Should().BeEquivalentTo(new { Volume = expected, Issue = expected });
        }

        [Test]
        public void should_export_a_preprint()
        {
            _work.WorkType = "preprint";
            _work.VenueName = "arXiv";
            _work.ArxivId = "2511.02864";
            _work.Doi = null;

            Export().Should().BeEquivalentTo(new { Type = "article", Publisher = "arXiv", ContainerTitle = (string)null, Number = "arXiv:2511.02864", Note = "arXiv:2511.02864", Url = "https://arxiv.org/abs/2511.02864" });
        }

        [TestCase("book", "book")]
        [TestCase("book-chapter", "chapter")]
        public void should_give_the_publisher_of_books(string workType, string type)
        {
            _work.WorkType = workType;
            _work.VenueName = "Cambridge University Press eBooks";

            Export().Should().BeEquivalentTo(new { Type = type, Publisher = "Cambridge University Press", ContainerTitle = (string)null });
        }

        [TestCase("book-chapter", "chapter")]
        [TestCase("conference-paper", "paper-conference")]
        [TestCase("something-new", "document")]
        [TestCase(null, "document")]
        public void should_give_the_type_and_where_it_is_published(string workType, string type)
        {
            _work.WorkType = workType;
            _work.VenueName = "Lecture Notes in Computer Science";

            Export().Should().BeEquivalentTo(new { Type = type, Publisher = (string)null, ContainerTitle = "Lecture Notes in Computer Science" });
        }

        [Test]
        public void should_give_only_the_year_when_the_day_is_not_known()
        {
            _work.ReleaseDate = new DateTime(2018, 1, 1);
            Export().Issued.DateParts.Single().Should().Equal(2018);

            _work.ReleaseDate = null;
            Export().Issued.Should().BeNull();
        }

        [Test]
        public void should_name_the_researcher_when_there_is_no_author_list()
        {
            GivenAuthors();

            Export().Author.Should().ContainSingle(a => a.Family == "Hayajneh");
        }

        [Test]
        public void should_export_the_whole_library_without_ids()
        {
            Subject.Export(null).Select(i => i.Id).Should().Equal("lonzettaSecurityVulnerabilitiesBluetooth2018", "W6");
            Subject.Export(new List<int>()).Should().HaveCount(2);
        }
    }
}
