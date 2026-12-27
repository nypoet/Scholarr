using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using Scholarr.Core.Books;
using Scholarr.Core.MetadataSource.Merge;
using Scholarr.Core.Test.Framework;

namespace Scholarr.Core.Test.MetadataSource.Merge
{
    [TestFixture]
    public class MetadataMergeServiceFixture : CoreTest<MetadataMergeService>
    {
        [Test]
        public void should_apply_crossref_before_arxiv()
        {
            var workVersion = new WorkVersion { Monitored = true, Overview = string.Empty };
            var work = new Work
            {
                WorkType = "article",
                Doi = "10.1/a",
                ArxivId = "2601.00001",
                Editions = new List<WorkVersion> { workVersion }
            };

            Mocker.GetMock<IProviderRecordRepository>()
                .Setup(r => r.Find(MetadataMerger.Crossref, It.Is<IEnumerable<string>>(ids => ids.Single() == "10.1/a")))
                .Returns(new List<ProviderRecord> { new () { Provider = "Crossref", Identifier = "10.1/a", Found = true, Overview = "From Crossref" } });
            Mocker.GetMock<IProviderRecordRepository>()
                .Setup(r => r.Find(MetadataMerger.Arxiv, It.Is<IEnumerable<string>>(ids => ids.Single() == "2601.00001")))
                .Returns(new List<ProviderRecord> { new () { Provider = "arXiv", Identifier = "2601.00001", Found = true, Overview = "From arXiv", Comment = "9 pages" } });

            Subject.ApplySaved(new[] { work });

            workVersion.Overview.Should().Be("From Crossref");
            workVersion.Disambiguation.Should().Be("9 pages");
            work.MetadataSources.Should().Contain("overview", "Crossref").And.Contain("comment", "arXiv");
        }
    }
}
