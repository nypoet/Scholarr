using System.Collections.Generic;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using Scholarr.Core.Books;
using Scholarr.Core.MediaFiles.WorkImport.Identification;
using Scholarr.Core.MetadataSource;
using Scholarr.Core.Parser.Model;
using Scholarr.Core.Test.Framework;

namespace Scholarr.Core.Test.MediaFiles.WorkImport.Identification
{
    [TestFixture]
    public class CandidateServiceFixture : CoreTest<CandidateService>
    {
        [Test]
        public void should_not_throw_on_metadata_provider_exception()
        {
            Mocker.GetMock<ISearchForNewWork>()
                .Setup(s => s.SearchForNewWork(It.IsAny<string>(), It.IsAny<string>(), true))
                .Throws(new MetadataProviderException("Bad search"));

            var workVersion = new LocalWorkVersion
            {
                LocalWorks = new List<LocalWork>
                {
                    new LocalWork
                    {
                        FileTrackInfo = new ParsedTrackInfo
                        {
                            Authors = new List<string> { "Author" },
                            BookTitle = "Book"
                        }
                    }
                }
            };

            Subject.GetRemoteCandidates(workVersion, null).Should().BeEmpty();
        }

        private static LocalWorkVersion WorkVersion(ParsedTrackInfo info) => new ()
        {
            LocalWorks = new List<LocalWork> { new LocalWork { FileTrackInfo = info } }
        };

        private static Work Work(string id) => new ()
        {
            ForeignBookId = id,
            Editions = new List<WorkVersion> { new WorkVersion { ForeignEditionId = id, Monitored = true } }
        };

        [Test]
        public void should_find_a_file_by_its_openalex_id_or_doi()
        {
            Mocker.GetMock<ISearchForNewWork>().Setup(s => s.SearchByOpenAlexId("W7240051353")).Returns(new List<Work> { Work("W7240051353") });
            Mocker.GetMock<ISearchForNewWork>().Setup(s => s.SearchByDoi("10.3390/fi17120554")).Returns(new List<Work> { Work("W4416000000") });

            Subject.GetRemoteCandidates(WorkVersion(new ParsedTrackInfo { OpenAlexId = "W7240051353" }), null)
                .Should().ContainSingle(c => c.WorkVersion.ForeignEditionId == "W7240051353");

            Subject.GetRemoteCandidates(WorkVersion(new ParsedTrackInfo { Doi = "10.3390/fi17120554" }), null)
                .Should().ContainSingle(c => c.WorkVersion.ForeignEditionId == "W4416000000");

            Mocker.GetMock<ISearchForNewWork>().Verify(s => s.SearchForNewWork(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<bool>()), Times.Never());
        }

        [Test]
        public void should_not_throw_when_the_doi_search_fails()
        {
            Mocker.GetMock<ISearchForNewWork>().Setup(s => s.SearchByDoi(It.IsAny<string>())).Throws(new MetadataProviderException("Bad search"));

            Subject.GetRemoteCandidates(WorkVersion(new ParsedTrackInfo { Doi = "10.3390/fi17120554" }), null).Should().BeEmpty();
        }
    }
}
