using System.IO;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Books;
using NzbDrone.Core.MediaFiles.BookImport;
using NzbDrone.Core.Test.Framework;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Fonts.Standard14Fonts;
using UglyToad.PdfPig.Writer;

namespace NzbDrone.Core.Test.MediaFiles.TrackImport
{
    [TestFixture]
    public class FirstPageCheckFixture : CoreTest<FirstPageCheck>
    {
        private Book _work;

        [SetUp]
        public void Setup()
        {
            _work = new Book
            {
                Title = "Healthcare Blockchain System Using Smart Contracts for Secure Automated Remote Patient Monitoring",
                Doi = "10.1007/s10916-018-0982-x",
                ArxivId = "2511.02864"
            };
        }

        private string Pdf(params string[] lines)
        {
            var builder = new PdfDocumentBuilder();
            var page = builder.AddPage(PageSize.A4);
            var font = builder.AddStandard14Font(Standard14Font.Helvetica);

            for (var i = 0; i < lines.Length; i++)
            {
                page.AddText(lines[i], 10, new PdfPoint(25, 800 - (i * 14)), font);
            }

            var path = Path.Combine(TempFolder, "paper.pdf");
            File.WriteAllBytes(path, builder.Build());

            return path;
        }

        [Test]
        public void its_own_doi_should_confirm_it()
        {
            FirstPageCheck.Compare("J Med Syst (2018) 42: 130 https://doi.org/10.1007/s10916-018-0982-x.", _work).Confirmed.Should().BeTrue();
        }

        [Test]
        public void its_arxiv_stamp_should_confirm_it()
        {
            FirstPageCheck.Compare("arXiv:2511.02864v3 [cs.CR] 4 Nov 2025", _work).Confirmed.Should().BeTrue();
        }

        [Test]
        public void an_old_style_arxiv_stamp_should_confirm_it()
        {
            _work.ArxivId = "math/0211159";

            FirstPageCheck.Compare("arXiv:math/0211159v1 [math.DG] 11 Nov 2002", _work).Confirmed.Should().BeTrue();
        }

        [Test]
        public void its_title_broken_over_lines_should_confirm_it()
        {
            FirstPageCheck.Compare("Healthcare Blockchain System Using Smart\nContracts for Secure Automated Remote Patient\nMonitoring\nThaier Hayajneh", _work).Confirmed.Should().BeTrue();
        }

        [Test]
        public void its_title_should_confirm_it_even_beside_another_doi()
        {
            // An accepted manuscript on a repository, carrying the repository's own DOI
            FirstPageCheck.Compare("10.5281/zenodo.1234567\nHealthcare Blockchain System Using Smart Contracts for Secure Automated Remote Patient Monitoring", _work)
                .Confirmed.Should().BeTrue();
        }

        [Test]
        public void another_doi_without_the_title_should_name_the_other_paper()
        {
            FirstPageCheck.Compare("Sensors 2017, 17, 2346; doi:10.3390/s17102346. Extrinsic Calibration of Camera and 2D Laser Sensors", _work)
                .Should().Be((false, "DOI 10.3390/s17102346"));
        }

        [Test]
        public void another_arxiv_id_without_the_title_should_name_the_other_paper()
        {
            FirstPageCheck.Compare("arXiv:1706.03762v7 [cs.CL] Attention Is All You Need", _work).Should().Be((false, "arXiv 1706.03762"));
        }

        [Test]
        public void a_page_naming_nothing_should_be_neither()
        {
            FirstPageCheck.Compare("Author's accepted manuscript. Abstract: we study things.", _work).Should().Be((false, (string)null));
        }

        [Test]
        public void a_pdf_of_another_paper_should_be_refused()
        {
            var path = Pdf("Sensors 2017, 17, 2346; doi:10.3390/s17102346", "Extrinsic Calibration of Camera and 2D Laser Sensors");

            Subject.Check(path, _work).Should().Be($"Page 1 names another paper (DOI 10.3390/s17102346), not \"{_work.Title}\"");
        }

        [Test]
        public void a_pdf_of_the_work_should_pass()
        {
            var path = Pdf("Healthcare Blockchain System Using Smart Contracts for Secure", "Automated Remote Patient Monitoring");

            Subject.Check(path, _work).Should().BeNull();
        }

        [Test]
        public void a_pdf_with_no_text_should_pass()
        {
            Subject.Check(Pdf(), _work).Should().BeNull();
        }

        [Test]
        public void a_file_that_cannot_be_read_should_pass()
        {
            var path = Path.Combine(TempFolder, "paper.pdf");
            File.WriteAllText(path, "%PDF-1.7 not really");

            Subject.Check(path, _work).Should().BeNull();
        }
    }
}
