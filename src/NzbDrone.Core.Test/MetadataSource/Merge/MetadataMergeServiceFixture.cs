using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Books;
using NzbDrone.Core.MetadataSource.Merge;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.MetadataSource.Merge
{
    [TestFixture]
    public class MetadataMergeServiceFixture : CoreTest<MetadataMergeService>
    {
        [Test]
        public void should_apply_crossref_before_arxiv()
        {
            var edition = new Edition { Monitored = true, Overview = string.Empty };
            var book = new Book
            {
                WorkType = "article",
                Links = new List<Links>
                {
                    new Links { Url = "https://doi.org/10.1/a", Name = "DOI" },
                    new Links { Url = "https://arxiv.org/abs/2601.00001", Name = "arXiv" }
                },
                Editions = new List<Edition> { edition }
            };

            Mocker.GetMock<IProviderRecordRepository>()
                .Setup(r => r.Find(MetadataMerger.Crossref, It.Is<IEnumerable<string>>(ids => ids.Single() == "10.1/a")))
                .Returns(new List<ProviderRecord> { new () { Provider = "Crossref", Identifier = "10.1/a", Found = true, Overview = "From Crossref" } });
            Mocker.GetMock<IProviderRecordRepository>()
                .Setup(r => r.Find(MetadataMerger.Arxiv, It.Is<IEnumerable<string>>(ids => ids.Single() == "2601.00001")))
                .Returns(new List<ProviderRecord> { new () { Provider = "arXiv", Identifier = "2601.00001", Found = true, Overview = "From arXiv", Comment = "9 pages" } });

            Subject.ApplySaved(new[] { book });

            edition.Overview.Should().Be("From Crossref");
            edition.Disambiguation.Should().Be("9 pages");
            book.MetadataSources.Should().Contain("overview", "Crossref").And.Contain("comment", "arXiv");
        }
    }
}
