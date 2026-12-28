using System.Collections.Generic;
using System.Linq;
using System.Text;
using FluentAssertions;
using NUnit.Framework;
using Scholarr.Core.MediaFiles.PdfDetails;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Tokens;

namespace Scholarr.Core.Test.MediaFiles
{
    [TestFixture]
    public class PdfDetailsWriterFixture
    {
        private const string Xmp = "<x:xmpmeta xmlns:x=\"adobe:ns:meta/\"><rdf:RDF xmlns:rdf=\"http://www.w3.org/1999/02/22-rdf-syntax-ns#\">" +
            "<rdf:Description rdf:about=\"\" xmlns:pdfaid=\"http://www.aiim.org/pdfa/ns/id/\" pdfaid:part=\"2\" xmlns:prism=\"http://prismstandard.org/namespaces/basic/2.1/\" prism:volume=\"99\" />" +
            "<rdf:Description rdf:about=\"\" xmlns:dc=\"http://purl.org/dc/elements/1.1/\"><dc:title><rdf:Alt><rdf:li xml:lang=\"x-default\">Old title</rdf:li></rdf:Alt></dc:title><dc:subject><rdf:Bag><rdf:li>keyword</rdf:li></rdf:Bag></dc:subject></rdf:Description>" +
            "</rdf:RDF></x:xmpmeta>";

        private static readonly byte[] WithXmp = TestPdfs.WithTable("/Info 4 0 R /ID [<0102> <0304>]",
            "/Metadata 5 0 R /Lang (en-US)",
            "<< /Title (Microsoft Word - final.doc) /Author (admin) /Keywords (IoT) /Producer (Word) /Domains#5B1#5D (sciencedirect.com \\(1\\)) /A#20b /N#23 >>",
            $"<< /Type /Metadata /Subtype /XML /Length {Xmp.Length} >>\nstream\n{Xmp}\nendstream");

        private PaperDetails _details;

        [SetUp]
        public void Setup()
        {
            _details = new PaperDetails
            {
                Title = "Security (in) Bluetooth – Erdős",
                Authors = new List<string> { "Angela M. Lonzetta", "Thaier S. Hayajneh" },
                Journal = "Journal of Sensor and Actuator Networks",
                Volume = "7",
                Issue = "3",
                Pages = "28-35",
                Date = "2018-07-19",
                Doi = "10.3390/jsan7030028",
                ArxivId = "1807.00001"
            };
        }

        private static IEnumerable<TestCaseData> Pdfs()
        {
            yield return new TestCaseData(WithXmp).SetName("table_with_details");
            yield return new TestCaseData(TestPdfs.WithTable()).SetName("table_without_details");
            yield return new TestCaseData(TestPdfs.WithLengthInObjectStream()).SetName("stream_without_details");
            yield return new TestCaseData(TestPdfs.WithLengthInObjectStream("Old", "Somebody")).SetName("stream_with_details");
        }

        private static string Info(byte[] file, string name)
        {
            using var document = PdfDocument.Open(file);

            return document.Information.DocumentInformationDictionary.TryGet(NameToken.Create(name), out var token)
                ? token is HexToken hex ? Encoding.BigEndianUnicode.GetString(hex.Bytes.ToArray().Skip(2).ToArray()) : ((StringToken)token).Data
                : null;
        }

        private static string Xml(byte[] file)
        {
            using var document = PdfDocument.Open(file);
            document.TryGetXmpMetadata(out var metadata).Should().BeTrue();

            return Encoding.UTF8.GetString(metadata.GetXmlBytes());
        }

        [TestCaseSource(nameof(Pdfs))]
        public void should_write_the_details_after_the_original(byte[] file)
        {
            var result = PdfDetailsWriter.Write(file, _details, false);

            result.Take(file.Length).Should().Equal(file);
            PdfDetailsWriter.Original(result).Should().Equal(file);

            Info(result, "Title").Should().Be("Security (in) Bluetooth – Erdős");
            Info(result, "Author").Should().Be("Angela M. Lonzetta; Thaier S. Hayajneh");
            Info(result, "Subject").Should().Be("Journal of Sensor and Actuator Networks, vol. 7, no. 3, pp. 28-35, 2018");
            Info(result, "doi").Should().Be("10.3390/jsan7030028");

            Xml(result).Should().ContainAll("Security (in) Bluetooth – Erdős",
                "<rdf:li>Angela M. Lonzetta</rdf:li><rdf:li>Thaier S. Hayajneh</rdf:li>",
                "<prism:doi>10.3390/jsan7030028</prism:doi>",
                "<prism:publicationName>Journal of Sensor and Actuator Networks</prism:publicationName>",
                "<prism:volume>7</prism:volume>",
                "<prism:number>3</prism:number>",
                "<prism:coverDate>2018-07-19</prism:coverDate>",
                "arXiv:1807.00001");
        }

        [Test]
        public void should_keep_everything_else()
        {
            var result = PdfDetailsWriter.Write(WithXmp, _details, false);

            Info(result, "Keywords").Should().Be("IoT");
            Info(result, "Producer").Should().Be("Word");
            Info(result, "Domains[1]").Should().Be("sciencedirect.com (1)");
            Encoding.Latin1.GetString(result.Skip(WithXmp.Length).ToArray()).Should().ContainAll("/Domains#5B1#5D", "/A#20b /N#23");
            Xml(result).Should().ContainAll("pdfaid:part=\"2\"", "<rdf:li>keyword</rdf:li>").And.NotContainAny("Old title", "\"99\"");

            using var document = PdfDocument.Open(result);
            document.Structure.Catalog.CatalogDictionary.ContainsKey(NameToken.Create("Lang")).Should().BeTrue();
        }

        [TestCase("D:20180719103000+02'00'", "2018-07-19T10:30:00+02:00")]
        [TestCase("D:20180719103000Z00'00'", "2018-07-19T10:30:00Z")]
        [TestCase("D:20180719103000", "2018-07-19T10:30:00")]
        public void should_copy_older_details_when_there_is_no_xmp(string date, string expected)
        {
            var file = TestPdfs.WithTable("/Info 4 0 R", "", $"<< /Keywords (IoT & \u0001more) /Creator (LaTeX) /CreationDate ({date}) /ModDate (yesterday) >>");

            Xml(PdfDetailsWriter.Write(file, _details, false)).Should()
                .ContainAll("<pdf:Keywords>IoT &amp; more</pdf:Keywords>", "<xmp:CreatorTool>LaTeX</xmp:CreatorTool>", $"<xmp:CreateDate>{expected}</xmp:CreateDate>")
                .And.NotContain("ModifyDate");
        }

        [Test]
        public void should_keep_an_abstract()
        {
            var text = string.Concat(Enumerable.Repeat("Bluetooth is a key component. ", 12)).Trim();
            var result = PdfDetailsWriter.Write(TestPdfs.WithTable("/Info 4 0 R", "", $"<< /Subject ({text}) >>"), _details, false);

            Info(result, "Subject").Should().Be(text);
            Xml(result).Should().ContainAll(text, "<prism:publicationName>Journal of Sensor and Actuator Networks<");
        }

        [Test]
        public void should_only_fill_gaps_when_asked()
        {
            var result = PdfDetailsWriter.Write(WithXmp, _details, true);

            Info(result, "Title").Should().Be("Microsoft Word - final.doc");
            Info(result, "Author").Should().Be("admin");
            Info(result, "doi").Should().Be("10.3390/jsan7030028");
            Xml(result).Should().ContainAll("Old title", "\"99\"", "<rdf:li>admin</rdf:li>", "<prism:number>3</prism:number>");
        }

        [Test]
        public void should_not_change_a_file_that_has_the_details_already()
        {
            var once = PdfDetailsWriter.Write(WithXmp, _details, false);

            PdfDetailsWriter.Write(once, _details, false).Should().Equal(once);
        }

        [Test]
        public void should_replace_what_it_wrote_before()
        {
            var once = PdfDetailsWriter.Write(WithXmp, _details, false);
            _details.Title = "Corrected";
            var twice = PdfDetailsWriter.Write(once, _details, false);

            Info(twice, "Title").Should().Be("Corrected");
            twice.Length.Should().BeLessThan(once.Length);
            PdfDetailsWriter.Original(twice).Should().Equal(WithXmp);
        }

        [Test]
        public void should_not_give_back_an_original_when_another_program_changed_the_file()
        {
            var result = PdfDetailsWriter.Write(WithXmp, _details, false);

            PdfDetailsWriter.Original(result.Concat(Encoding.ASCII.GetBytes("1 0 obj\n<< >>\nendobj\n%%EOF\n")).ToArray()).Should().BeNull();

            result[20] ^= 1;
            PdfDetailsWriter.Original(result).Should().BeNull();
            PdfDetailsWriter.Original(WithXmp).Should().BeNull();
        }

        [Test]
        public void should_leave_a_signed_file_alone()
        {
            Refused(TestPdfs.WithTable("", "/AcroForm << /SigFlags 3 /Fields [] >>")).Should().Be("it is signed");
            Refused(TestPdfs.WithTable("", "/Perms << /DocMDP 2 0 R >>")).Should().Be("it is signed");
        }

        [Test]
        public void should_leave_a_damaged_file_alone()
        {
            var text = Encoding.Latin1.GetString(WithXmp);
            var damaged = Encoding.Latin1.GetBytes(text.Substring(0, text.LastIndexOf("startxref")) + "startxref\n7\n%%EOF");

            Refused(damaged).Should().Be("its table of contents is damaged");
        }

        [Test]
        public void should_not_read_a_dtd_in_the_xml()
        {
            var xml = "<!DOCTYPE x [<!ENTITY e SYSTEM \"file:///etc/passwd\">]>" + Xmp.Replace("keyword", "&e;");
            var file = TestPdfs.WithTable("", "/Metadata 4 0 R", $"<< /Type /Metadata /Subtype /XML /Length {xml.Length} >>\nstream\n{xml}\nendstream");

            Xml(PdfDetailsWriter.Write(file, _details, false)).Should().Contain("Security (in) Bluetooth").And.NotContainAny("DOCTYPE", "root:");
        }

        private string Refused(byte[] file)
        {
            return Assert.Throws<PdfDetailsException>(() => PdfDetailsWriter.Write(file, _details, false)).Message;
        }
    }
}
