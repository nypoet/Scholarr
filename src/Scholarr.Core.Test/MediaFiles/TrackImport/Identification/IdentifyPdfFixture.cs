using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using Scholarr.Core.Books;
using Scholarr.Core.MediaFiles.WorkImport;
using Scholarr.Core.MediaFiles.WorkImport.Identification;
using Scholarr.Core.Parser.Model;
using Scholarr.Core.Test.Framework;

namespace Scholarr.Core.Test.MediaFiles.WorkImport.Identification
{
    [TestFixture]
    public class IdentifyPdfFixture : CoreTest<IdentificationService>
    {
        private readonly List<LocalWork> _files = new () { new LocalWork { Path = "/library/paper.pdf", FileTrackInfo = new ParsedTrackInfo() } };

        [SetUp]
        public void Setup()
        {
            Mocker.GetMock<ITrackGroupingService>().Setup(s => s.GroupTracks(It.IsAny<List<LocalWork>>()))
                .Returns(new List<LocalWorkVersion> { new LocalWorkVersion(_files) });
        }

        private LocalWorkVersion Identify(int? workId, bool addNew)
        {
            var metadata = new ResearcherMetadata { Name = "Thaier S. Hayajneh" };
            var work = new Work
            {
                Id = workId ?? 0,
                ForeignWorkId = "W1",
                ResearcherMetadata = metadata,
                Researcher = new Researcher { Metadata = metadata },
                Versions = new List<WorkVersion> { new () { ForeignVersionId = "a" }, new () { ForeignVersionId = "b", Monitored = true } }
            };

            Mocker.GetMock<IPaperRecogniser>().Setup(s => s.Recognise(_files[0])).Returns(workId == null ? null : work);

            return Subject.Identify(_files, new IdentificationOverrides(), new ImportDecisionMakerConfig { AddNewResearchers = addNew }).Single();
        }

        [TestCase(7, false, true)]
        [TestCase(0, true, true)]
        [TestCase(0, false, false)]
        [TestCase(null, true, false)]
        public void a_pdf_should_get_only_the_work_it_was_recognised_as(int? workId, bool addNew, bool matched)
        {
            var release = Identify(workId, addNew);

            release.WorkVersion?.ForeignVersionId.Should().Be(matched ? "b" : null);
            (release.WorkVersion != null).Should().Be(matched);

            if (matched)
            {
                release.Distance.NormalizedDistance().Should().Be(0);
                release.LocalWorks.Single().Work.ForeignWorkId.Should().Be("W1");
            }

            Mocker.GetMock<ICandidateService>().VerifyNoOtherCalls();
        }
    }
}
