using System.Collections.Generic;
using FluentAssertions;
using NUnit.Framework;
using Scholarr.Api.V1.Books;
using Scholarr.Core.Books;
using Scholarr.Test.Common;

namespace Scholarr.Api.Test.Books
{
    [TestFixture]
    public class WorkResourceMapperFixture : TestBase
    {
        private static Work Work() => new ()
        {
            ForeignWorkId = "W4416000000",
            Title = "Securing smart contracts",
            Doi = "10.3390/fi17120554",
            ArxivId = "2511.02864",
            Volume = "7",
            Issue = "3",
            Pages = "28",
            VenueId = "S4210183390",
            VenueName = "Future Internet",
            CitationCount = 12,
            IsRetracted = true,
            OpenAccessStatus = "gold",
            Citekey = "blockSecuringSmartContracts2025",
            Links = new List<Links>
            {
                new () { Url = "https://doi.org/10.3390/fi17120554", Name = "DOI" },
                new () { Url = "https://openalex.org/W4416000000", Name = "OpenAlex" },
                new () { Url = "https://arxiv.org/abs/2511.02864", Name = "arXiv" }
            },
            Versions = new List<WorkVersion>
            {
                new () { Monitored = true, VersionType = VersionType.Accepted, Title = "Securing smart contracts", Links = new List<Links> { new () { Url = "https://www.mdpi.com/x", Name = "Future Internet" } } }
            }
        };

        [Test]
        public void should_send_paper_fields()
        {
            var resource = Work().ToResource();

            resource.VersionType.Should().Be(VersionType.Accepted);

            resource.Doi.Should().Be("10.3390/fi17120554");
            resource.ArxivId.Should().Be("2511.02864");
            (resource.Volume, resource.Issue, resource.Pages).Should().Be(("7", "3", "28"));
            resource.VenueId.Should().Be("S4210183390");
            resource.VenueName.Should().Be("Future Internet");
            resource.CitationCount.Should().Be(12);
            resource.IsRetracted.Should().BeTrue();
            resource.OpenAccessStatus.Should().Be("gold");
            resource.Citekey.Should().Be("blockSecuringSmartContracts2025");
        }

        // #87
        [Test]
        public void should_send_every_researcher()
        {
            var work = Work();
            work.WorkAuthors = new List<WorkAuthor>
            {
                new () { Position = 1, Name = "Bassam J. Mohd", ForeignResearcherId = "A1" },
                new () { Position = 2, Name = "Thaier S. Hayajneh", ForeignResearcherId = "A5059809226", Orcid = "0000-0002-0140-7641", ResearcherId = 3 }
            };
            work.WorkAuthorsTruncated = true;

            var resource = work.ToResource();

            resource.Authors.Should().HaveCount(2);
            resource.Authors[0].AuthorId.Should().BeNull();
            resource.Authors[1].Should().BeEquivalentTo(work.WorkAuthors.Value[1], o => o.ExcludingMissingMembers());
            resource.AuthorsTruncated.Should().BeTrue();
        }

        // #88: lists show last names, by the same rules as file names
        [TestCase("Thaier S. Hayajneh", "Hayajneh")]
        [TestCase("Ludwig van Beethoven", "van Beethoven")]
        [TestCase("Plato", "Plato")]
        public void should_send_each_authors_last_name(string name, string lastName)
        {
            new List<WorkAuthor> { new () { Name = name } }.ToResource().Should().ContainSingle(a => a.LastName == lastName);
        }

        // Works refreshed before #43 still store DOI and arXiv links; they are fields now
        [Test]
        public void should_not_repeat_doi_and_arxiv_as_links()
        {
            Work().ToResource().Links.Should().Equal(
                new[] { "OpenAlex", "Future Internet" },
                (link, name) => link.Name == name);
        }
    }
}
