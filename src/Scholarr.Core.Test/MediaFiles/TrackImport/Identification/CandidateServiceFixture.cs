using System.Collections.Generic;
using System.Linq;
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
                            WorkTitle = "Book"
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
            ForeignWorkId = id,
            Versions = new List<WorkVersion> { new WorkVersion { ForeignVersionId = id, Monitored = true } }
        };

        [Test]
        public void should_find_a_file_by_its_openalex_id_or_doi()
        {
            Mocker.GetMock<ISearchForNewWork>().Setup(s => s.SearchByOpenAlexId("W7240051353")).Returns(new List<Work> { Work("W7240051353") });
            Mocker.GetMock<ISearchForNewWork>().Setup(s => s.SearchByDoi("10.3390/fi17120554")).Returns(new List<Work> { Work("W4416000000") });

            Subject.GetRemoteCandidates(WorkVersion(new ParsedTrackInfo { OpenAlexId = "W7240051353" }), null)
                .Should().ContainSingle(c => c.WorkVersion.ForeignVersionId == "W7240051353");

            Subject.GetRemoteCandidates(WorkVersion(new ParsedTrackInfo { Doi = "10.3390/fi17120554" }), null)
                .Should().ContainSingle(c => c.WorkVersion.ForeignVersionId == "W4416000000");

            Mocker.GetMock<ISearchForNewWork>().Verify(s => s.SearchForNewWork(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<bool>()), Times.Never());
        }

        [Test]
        public void a_work_found_online_should_be_the_one_in_the_library()
        {
            var inLibrary = Work("W4416000000");
            inLibrary.Id = 7;

            Mocker.GetMock<ISearchForNewWork>().Setup(s => s.SearchByDoi("10.3390/fi17120554")).Returns(new List<Work> { Work("W4416000000") });
            Mocker.GetMock<IWorkService>().Setup(s => s.FindById("W4416000000")).Returns(inLibrary);

            Subject.GetRemoteCandidates(WorkVersion(new ParsedTrackInfo { Doi = "10.3390/fi17120554" }), null)
                .Should().ContainSingle(c => c.WorkVersion.Work.Value.Id == 7);
        }

        [Test]
        public void a_file_should_get_the_work_found_online()
        {
            var found = Work("W4416000000");
            found.Researcher = new Researcher { Metadata = new ResearcherMetadata { Name = "Thaier S. Hayajneh" } };
            found.ResearcherMetadata = found.Researcher.Value.Metadata.Value;

            Mocker.GetMock<ISearchForNewWork>().Setup(s => s.SearchByDoi("10.3390/fi17120554")).Returns(new List<Work> { found });

            var file = WorkVersion(new ParsedTrackInfo { Doi = "10.3390/fi17120554" });
            file.WorkVersion = Subject.GetRemoteCandidates(file, null).Single().WorkVersion;
            file.ExistingTracks = new List<LocalWork>();
            file.PopulateMatch(false);

            file.LocalWorks.Single().Work.ForeignWorkId.Should().Be("W4416000000");
            file.LocalWorks.Single().Researcher.Name.Should().Be("Thaier S. Hayajneh");
        }

        [Test]
        public void should_not_throw_when_the_doi_search_fails()
        {
            Mocker.GetMock<ISearchForNewWork>().Setup(s => s.SearchByDoi(It.IsAny<string>())).Throws(new MetadataProviderException("Bad search"));

            Subject.GetRemoteCandidates(WorkVersion(new ParsedTrackInfo { Doi = "10.3390/fi17120554" }), null).Should().BeEmpty();
        }
    }
}
