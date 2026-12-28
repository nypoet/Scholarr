using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using Scholarr.Core.Books;
using Scholarr.Core.MediaFiles.WorkImport;
using Scholarr.Core.MediaFiles.WorkImport.Identification;
using Scholarr.Core.MetadataSource;
using Scholarr.Core.Parser.Model;
using Scholarr.Core.Test.Framework;

namespace Scholarr.Core.Test.MediaFiles.WorkImport.Identification
{
    [TestFixture]
    public class PaperRecogniserFixture : CoreTest<PaperRecogniser>
    {
        private const string Bluetooth = "Security Vulnerabilities in Bluetooth Technology as Used in IoT";
        private const string Firewalls = "Performance and Information Security Evaluation with Firewalls";
        private const string Text = "abstract we study many things here and report what was found by using several methods on one large set of data that others had made before us with care over some years";

        private Work _bluetooth;
        private Work _firewalls;

        [SetUp]
        public void Setup()
        {
            _bluetooth = Paper(1, Bluetooth, "10.3390/jsan7030028");
            _firewalls = Paper(2, Firewalls, "10.14257/ijsia.2013.7.6.36");

            Mocker.GetMock<ISearchForNewWork>().SetReturnsDefault(new List<Work>());
            GivenLibrary(_bluetooth, _firewalls);
        }

        private static Work Paper(int id, string title, string doi) => new ()
        {
            Id = id,
            ForeignWorkId = "W" + doi,
            Title = title,
            Doi = doi,
            ResearcherMetadata = new ResearcherMetadata { Name = "Thaier S. Hayajneh" }
        };

        private void GivenLibrary(params Work[] works)
        {
            var service = Mocker.GetMock<IWorkService>();
            service.Setup(s => s.GetTitles()).Returns(works.ToDictionary(w => w.Id, w => w.Title));
            service.Setup(s => s.GetWorks(It.IsAny<IEnumerable<int>>())).Returns((IEnumerable<int> ids) => works.Where(w => ids.Contains(w.Id)).ToList());
            service.Setup(s => s.FindByDoiOrArxivId(It.IsAny<string>(), It.IsAny<string>()))
                .Returns((string doi, string arxivId) => works.Where(w => doi != null ? w.Doi == doi : w.ArxivId == arxivId).ToList());
        }

        private Work Recognise(string name, string page = null, string stored = null)
        {
            Mocker.GetMock<IFirstPageCheck>().Setup(s => s.Read(It.IsAny<string>())).Returns(page);

            return Subject.Recognise(new LocalWork { Path = $"/library/{name}.pdf", FileTrackInfo = new ParsedTrackInfo { WorkTitle = stored } });
        }

        [Test]
        public void should_use_the_doi_on_page_1()
        {
            Recognise("download (3)", $"{Bluetooth} doi:10.3390/jsan7030028").Should().Be(_bluetooth);

            Mocker.GetMock<ISearchForNewWork>().VerifyNoOtherCalls();
        }

        [Test]
        public void should_use_the_arxiv_number_on_page_1()
        {
            _bluetooth.ArxivId = "1807.01234";

            Recognise("download (3)", $"{Bluetooth} arXiv:1807.01234v2").Should().Be(_bluetooth);
        }

        [Test]
        public void should_not_use_the_doi_of_a_paper_page_1_cites()
        {
            Recognise("download (3)", $"Another paper altogether. {Text}. As in doi:10.3390/jsan7030028").Should().BeNull();
        }

        [Test]
        public void should_use_the_title_stored_in_the_pdf()
        {
            Recognise("download (3)", null, Bluetooth).Should().Be(_bluetooth);
        }

        [TestCase("Thaier S. Hayajneh - Security Vulnerabilities in Bluetooth Technology as Used in IoT (2018) [Published Version, www.mdpi.com] PDF")]
        [TestCase("Hayajneh et al. - 2018 - Security Vulnerabilities in Bluetooth Technology as Used in IoT")]
        [TestCase("Security_Vulnerabilities_in_Bluetooth_Technology_as_Used_in_IoT")]
        [TestCase("Thaier S. Hayajneh - Security Vulnerabilities in Bluetooth Techno [arXiv v1] PDF")]
        public void should_use_the_title_in_the_name(string name)
        {
            Recognise(name).Should().Be(_bluetooth);
            Recognise(name, $"{Text} {Bluetooth}").Should().Be(_bluetooth);
        }

        [Test]
        public void should_not_use_the_name_when_page_1_is_another_paper()
        {
            Recognise(Bluetooth, $"{Text}").Should().BeNull();
            Recognise(Bluetooth, "Short page doi:10.1000/other").Should().BeNull();
            Recognise(Bluetooth, $"{Firewalls} doi:10.14257/ijsia.2013.7.6.36").Should().Be(_firewalls);
        }

        [Test]
        public void should_not_choose_between_papers_with_similar_titles()
        {
            GivenLibrary(Paper(3, "A Survey of Wireless Security: Attacks", "10.1/a"), Paper(4, "A Survey of Wireless Security: Defences", "10.1/b"));
            Recognise("A Survey of Wireless Security").Should().BeNull();

            var same = Paper(5, "A Survey of Wireless Security", "10.1/c");
            GivenLibrary(same, Paper(3, "A Survey of Wireless Security: Attacks", "10.1/a"));
            Recognise("A Survey of Wireless Security").Should().Be(same);
        }

        [TestCase("MalScore", true)]
        [TestCase("Mal", false)]
        public void a_short_title_should_be_the_whole_title(string name, bool found)
        {
            GivenLibrary(Paper(6, "MalScore", "10.1/d"));

            (Recognise(name) != null).Should().Be(found);
        }

        [Test]
        public void should_search_online_by_title_alone()
        {
            GivenLibrary();
            Mocker.GetMock<ISearchForNewWork>().Setup(s => s.SearchForNewWork(Bluetooth, null, true)).Returns(new List<Work> { _firewalls, _bluetooth });

            Recognise("Thaier S. Hayajneh - " + Bluetooth).Should().Be(_bluetooth);

            // Nothing in the file names the researcher
            Recognise(Bluetooth).Should().BeNull();
        }

        [Test]
        public void should_cope_with_a_failed_search()
        {
            GivenLibrary();
            Mocker.GetMock<ISearchForNewWork>().Setup(s => s.SearchForNewWork(It.IsAny<string>(), null, true)).Throws(new MetadataProviderException("Bad search"));

            Recognise(Bluetooth).Should().BeNull();
        }
    }
}
