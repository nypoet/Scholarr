using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ParserTests
{
    // #52: which version a PDF is, from its release or file name
    [TestFixture]
    public class PdfVersionParserFixture : CoreTest
    {
        [TestCase("Hayajneh - Securing smart contracts [arXiv 2511.02864v3] PDF", 5, 3)]
        [TestCase("2511.02864v1.pdf", 5, 1)]
        [TestCase("math_0409186v2.pdf", 5, 2)]
        [TestCase("hep-th/9901001v12 PDF", 5, 12)]
        [TestCase("Securing smart contracts (2025) - Preprint.pdf", 5, 0)]
        [TestCase("Securing smart contracts arxiv.pdf", 5, 0)]
        [TestCase("Thaier S. Hayajneh - Biometric Authentication (2018) [Preprint, www.preprints.org] PDF", 5, 0)]
        [TestCase("Healthcare Blockchain System (2018) - Accepted Manuscript.pdf", 6, 1)]
        [TestCase("Healthcare_Blockchain_System_AAM.pdf", 6, 1)]
        [TestCase("Healthcare Blockchain System postprint.pdf", 6, 1)]
        [TestCase("Healthcare Blockchain System (2018) - Published Version.pdf", 7, 1)]
        [TestCase("Healthcare Blockchain System VoR.pdf", 7, 1)]
        [TestCase("Healthcare Blockchain System - Version of Record PDF", 7, 1)]
        [TestCase("Healthcare Blockchain System (2018).pdf", 1, 1)]
        [TestCase("Healthcare Blockchain System 2018 PDF", 1, 1)]
        [TestCase("Angst vor der Blockchain (2018).pdf", 1, 1)]
        public void should_parse_pdf_version(string name, int quality, int revision)
        {
            var result = QualityParser.ParseQuality(name);

            result.Quality.Should().Be(Quality.FindById(quality));
            result.Revision.Version.Should().Be(revision);
        }

        // The words only describe PDFs; e-books and audio keep their own qualities
        [TestCase("Securing smart contracts arXiv 2511.02864v3 EPUB", 3)]
        [TestCase("Some Book Published Version (2018) MP3", 10)]
        public void should_leave_other_formats_alone(string name, int quality)
        {
            QualityParser.ParseQuality(name).Quality.Should().Be(Quality.FindById(quality));
        }

        [Test]
        public void a_published_proper_should_stay_proper()
        {
            var result = QualityParser.ParseQuality("Healthcare Blockchain System Published Version PROPER PDF");

            result.Quality.Should().Be(Quality.PublishedPDF);
            result.Revision.Version.Should().Be(2);
        }
    }
}
