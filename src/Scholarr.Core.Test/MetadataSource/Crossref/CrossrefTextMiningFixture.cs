using System.Collections.Generic;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using Scholarr.Core.Books;
using Scholarr.Core.MetadataSource;
using Scholarr.Core.MetadataSource.Crossref;
using Scholarr.Core.Test.Framework;

namespace Scholarr.Core.Test.MetadataSource.Crossref
{
    // #78: the work's keyless Crossref text-mining link, with Hayajneh's EUDL paper as the example
    [TestFixture]
    public class CrossrefTextMiningFixture : CoreTest<CrossrefTextMining>
    {
        private const string Doi = "10.4108/eai.13-7-2018.155079";
        private const string Published = "Thaier S. Hayajneh - Secure Medical Sensor Networks (2018) [Published Version, eudl.eu] PDF";
        private const string Accepted = "Thaier S. Hayajneh - Secure Medical Sensor Networks (2018) [Accepted Manuscript, eudl.eu] PDF";
        private const string FailedUrl = "http://eudl.eu/pdf/10.4108/eai.13-7-2018.155079";
        private const string EaiPdf = "https://publications.eai.eu/index.php/phat/article/download/1290/1111";

        private List<WorkVersion> _copies;
        private List<CrossrefLinkResource> _links;

        [SetUp]
        public void Setup()
        {
            _copies = new List<WorkVersion> { new () { IsOpenAccess = true, VersionType = VersionType.Published, PdfUrl = FailedUrl } };
            _links = new List<CrossrefLinkResource>();

            Mocker.GetMock<IWorkService>().Setup(s => s.FindById("W2884372474")).Returns(new Work { Id = 7, Doi = Doi });
            Mocker.GetMock<IWorkVersionService>().Setup(s => s.GetWorkVersionsByWork(7)).Returns(() => _copies);
            Mocker.GetMock<ICrossrefProxy>().Setup(s => s.GetWork(Doi)).Returns(() => new CrossrefWorkResource { Doi = Doi, Link = _links });
        }

        private void GivenLink(string url, string type = "application/pdf", string version = "vor", string application = "text-mining")
        {
            _links.Add(new CrossrefLinkResource { Url = url, ContentType = type, ContentVersion = version, IntendedApplication = application });
        }

        private string Find(string title = Published)
        {
            return Subject.FindPdf("W2884372474", title, FailedUrl);
        }

        [Test]
        public void should_find_the_text_mining_pdf_of_the_same_version()
        {
            GivenLink("https://publications.eai.eu/similarity.pdf", application: "similarity-checking");
            GivenLink("https://publications.eai.eu/fulltext.xml", type: "application/xml");
            GivenLink("https://publications.eai.eu/accepted.pdf", version: "am");
            GivenLink(EaiPdf);

            Find().Should().Be(EaiPdf);
        }

        [Test]
        public void should_match_an_accepted_manuscript_to_am()
        {
            _copies.Add(new WorkVersion { IsOpenAccess = true, VersionType = VersionType.Accepted });
            GivenLink(EaiPdf);
            GivenLink("https://publications.eai.eu/accepted.pdf", version: "am");

            Find(Accepted).Should().Be("https://publications.eai.eu/accepted.pdf");
        }

        [Test]
        public void should_skip_links_that_need_a_key_and_the_link_that_failed()
        {
            GivenLink("https://onlinelibrary.wiley.com/doi/pdf/10.1002/cta.3098");
            GivenLink("https://api.elsevier.com/content/article/PII:S0167739X17304661");
            GivenLink("https://eudl.eu/pdf/10.4108/eai.13-7-2018.155079");

            Find().Should().BeNull();
        }

        [Test]
        public void should_not_ask_crossref_without_an_open_copy_of_that_version()
        {
            _copies[0].IsOpenAccess = false;
            GivenLink(EaiPdf);

            Find().Should().BeNull();
            Mocker.GetMock<ICrossrefProxy>().Verify(s => s.GetWork(It.IsAny<string>()), Times.Never());
        }

        [Test]
        public void should_not_ask_crossref_for_a_work_without_a_doi()
        {
            Mocker.GetMock<IWorkService>().Setup(s => s.FindById("W2884372474")).Returns(new Work { Id = 7 });

            Find().Should().BeNull();
            Mocker.GetMock<ICrossrefProxy>().Verify(s => s.GetWork(It.IsAny<string>()), Times.Never());
        }

        [Test]
        public void should_give_nothing_when_crossref_cannot_be_asked()
        {
            Mocker.GetMock<ICrossrefProxy>().Setup(s => s.GetWork(Doi)).Throws(new MetadataProviderException(CrossrefProxy.NoContactMessage));

            Find().Should().BeNull();
        }

        [Test]
        public void should_read_crossref_links()
        {
            var work = CrossrefProxy.Deserialize<CrossrefResponse<CrossrefWorkResource>>(
                @"{""message"":{""link"":[{""URL"":""" + EaiPdf + @""",""content-type"":""application/pdf"",""content-version"":""vor"",""intended-application"":""text-mining""}]}}").Message;

            work.Link.Should().ContainSingle();
            work.Link[0].Url.Should().Be(EaiPdf);
            work.Link[0].ContentType.Should().Be("application/pdf");
            work.Link[0].ContentVersion.Should().Be("vor");
            work.Link[0].IntendedApplication.Should().Be("text-mining");
        }
    }
}
