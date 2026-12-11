using System.Collections.Generic;
using System.IO;
using System.IO.Abstractions;
using System.IO.Compression;
using System.Linq;
using System.Text;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.MediaFiles.BookImport;
using NzbDrone.Core.Test.Framework;
using PdfSharpCore.Pdf;

namespace NzbDrone.Core.Test.MediaFiles.TrackImport
{
    [TestFixture]
    public class ImportFileValidatorFixture : CoreTest<ImportFileValidator>
    {
        [SetUp]
        public void Setup()
        {
            Mocker.GetMock<IConfigService>().SetupGet(c => c.MaximumDocumentSize).Returns(1);
            Mocker.GetMock<IConfigService>().SetupGet(c => c.MaximumAudioSize).Returns(2);
        }

        private string Check(string name, byte[] content)
        {
            var path = Path.Combine(TempFolder, name);
            File.WriteAllBytes(path, content);

            return Subject.Check(new FileSystem().FileInfo.FromFileName(path));
        }

        private static byte[] Pdf(string userPassword = null, string ownerPassword = null)
        {
            using var document = new PdfDocument();
            document.AddPage();

            if (userPassword != null || ownerPassword != null)
            {
                document.SecuritySettings.UserPassword = userPassword;
                document.SecuritySettings.OwnerPassword = ownerPassword ?? userPassword;
            }

            using var stream = new MemoryStream();
            document.Save(stream, false);

            return stream.ToArray();
        }

        // A PDF 1.5 whose page content stream keeps its /Length in an object stream, as LaTeX output
        // often does. PdfSharpCore can't open it (#73).
        private static byte[] PdfWithLengthInObjectStream()
        {
            const string content = "BT ET";
            var objects = new[]
            {
                (1, "<< /Type /Catalog /Pages 2 0 R >>"),
                (2, "<< /Type /Pages /Kids [3 0 R] /Count 1 >>"),
                (3, "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 612 792] /Contents 5 0 R >>"),
                (6, content.Length.ToString())
            };

            var body = new StringBuilder();
            var offsets = new List<string>();

            foreach (var (number, text) in objects)
            {
                offsets.Add($"{number} {body.Length}");
                body.Append(text).Append('\n');
            }

            var header = string.Join(" ", offsets) + "\n";
            var packed = Deflate(Encoding.ASCII.GetBytes(header + body));

            using var pdf = new MemoryStream();
            void Write(string text) => pdf.Write(Encoding.ASCII.GetBytes(text));

            Write("%PDF-1.5\n");
            var objectStream = (int)pdf.Length;
            Write($"4 0 obj\n<< /Type /ObjStm /N {objects.Length} /First {header.Length} /Filter /FlateDecode /Length {packed.Length} >>\nstream\n");
            pdf.Write(packed);
            Write("\nendstream\nendobj\n");

            var contentStream = (int)pdf.Length;
            Write($"5 0 obj\n<< /Length 6 0 R >>\nstream\n{content}\nendstream\nendobj\n");

            // Cross-reference stream: type 0 = free, 1 = at an offset, 2 = inside object stream 4
            var xrefOffset = (int)pdf.Length;
            var rows = new[] { (0, 0, 255), (2, 4, 0), (2, 4, 1), (2, 4, 2), (1, objectStream, 0), (1, contentStream, 0), (2, 4, 3), (1, xrefOffset, 0) };
            var xref = Deflate(rows.SelectMany(r => new[] { (byte)r.Item1, (byte)(r.Item2 >> 16), (byte)(r.Item2 >> 8), (byte)r.Item2, (byte)r.Item3 }).ToArray());

            Write($"7 0 obj\n<< /Type /XRef /Size 8 /W [1 3 1] /Root 1 0 R /Filter /FlateDecode /Length {xref.Length} >>\nstream\n");
            pdf.Write(xref);
            Write($"\nendstream\nendobj\nstartxref\n{xrefOffset}\n%%EOF\n");

            return pdf.ToArray();
        }

        private static byte[] Deflate(byte[] data)
        {
            using var output = new MemoryStream();

            using (var zlib = new ZLibStream(output, CompressionLevel.Optimal, true))
            {
                zlib.Write(data);
            }

            return output.ToArray();
        }

        private static byte[] Bytes(string start, int offset = 0, int length = 256)
        {
            var bytes = new byte[length];
            Encoding.ASCII.GetBytes(start).CopyTo(bytes, offset);

            return bytes;
        }

        private static byte[] Epub(bool marker)
        {
            using var stream = new MemoryStream();

            using (var zip = new ZipArchive(stream, ZipArchiveMode.Create, true))
            {
                var entry = zip.CreateEntry(marker ? "mimetype" : "chapter.xhtml", CompressionLevel.NoCompression);

                using var writer = new StreamWriter(entry.Open());
                writer.Write(marker ? "application/epub+zip" : "<html/>");
            }

            return stream.ToArray();
        }

        [Test]
        public void a_real_pdf_should_pass()
        {
            Check("paper.pdf", Pdf()).Should().BeNull();
        }

        [Test]
        public void a_pdf_with_lengths_in_an_object_stream_should_pass()
        {
            Check("paper.pdf", PdfWithLengthInObjectStream()).Should().BeNull();
        }

        [Test]
        public void a_pdf_restricted_only_by_its_owner_should_pass()
        {
            Check("paper.pdf", Pdf(ownerPassword: "publisher")).Should().BeNull();
        }

        [Test]
        public void a_pdf_locked_with_a_password_should_be_refused()
        {
            Check("paper.pdf", Pdf(userPassword: "secret")).Should().Be("The PDF is locked with a password");
        }

        [Test]
        public void a_web_page_saved_as_pdf_should_be_refused()
        {
            Check("paper.pdf", Encoding.ASCII.GetBytes("<!DOCTYPE html><html><body>Access denied</body></html>"))
                .Should().Be("The file isn't a real PDF file");
        }

        [Test]
        public void a_cut_off_pdf_should_be_refused()
        {
            Check("paper.pdf", Pdf().Take(300).ToArray()).Should().Be("The PDF is damaged and can't be opened");
        }

        [Test]
        public void an_empty_file_should_be_refused()
        {
            Check("paper.pdf", new byte[0]).Should().Be("The file is empty");
        }

        [Test]
        public void a_document_over_the_cap_should_be_refused()
        {
            Check("paper.pdf", Bytes("%PDF-1.7", length: 1536 * 1024)).Should().Be("The file is 1 MB, more than the 1 MB limit for documents");
        }

        [Test]
        public void audio_should_have_its_own_cap()
        {
            Check("talk.mp3", Bytes("ID3", length: 1536 * 1024)).Should().BeNull();
            Check("talk.mp3", Bytes("ID3", length: 3 * 1024 * 1024)).Should().Be("The file is 3 MB, more than the 2 MB limit for audio");
        }

        [Test]
        public void epub_should_be_a_zip_that_says_epub()
        {
            Check("book.epub", Epub(true)).Should().BeNull();
            Check("book.epub", Epub(false)).Should().Be("The file isn't a real EPUB file");
        }

        [TestCase("book.mobi", "BOOKMOBI", 60)]
        [TestCase("book.azw3", "BOOKMOBI", 60)]
        [TestCase("book.m4b", "ftyp", 4)]
        [TestCase("talk.m4a", "ftyp", 4)]
        [TestCase("talk.mp3", "ID3", 0)]
        [TestCase("talk.flac", "fLaC", 0)]
        [TestCase("talk.flac", "ID3", 0)]
        [TestCase("talk.ogg", "OggS", 0)]
        [TestCase("talk.ape", "MAC ", 0)]
        [TestCase("talk.wavpack", "wvpk", 0)]
        public void each_format_should_pass_with_its_signature(string name, string signature, int offset)
        {
            Check(name, Bytes(signature, offset)).Should().BeNull();
        }

        [TestCase("book.mobi")]
        [TestCase("book.m4b")]
        [TestCase("talk.mp3")]
        [TestCase("talk.flac")]
        [TestCase("talk.ogg")]
        [TestCase("talk.wav")]
        [TestCase("talk.wma")]
        public void each_format_should_be_refused_without_its_signature(string name)
        {
            Check(name, Encoding.ASCII.GetBytes("<html>Not found</html>")).Should().StartWith("The file isn't a real");
        }

        [Test]
        public void mp3_may_start_with_a_frame_sync()
        {
            Check("talk.mp3", new byte[] { 0xFF, 0xFB, 0x90, 0x64, 0, 0, 0, 0 }).Should().BeNull();
        }

        [Test]
        public void wav_and_wma_should_pass_with_their_headers()
        {
            var wav = Bytes("RIFF");
            Encoding.ASCII.GetBytes("WAVE").CopyTo(wav, 8);
            Check("talk.wav", wav).Should().BeNull();

            Check("talk.wma", new byte[] { 0x30, 0x26, 0xB2, 0x75, 0x8E, 0x66, 0xCF, 0x11, 0xA6, 0xD9 }).Should().BeNull();
        }

        [Test]
        public void raw_aac_has_no_signature_and_should_only_be_size_checked()
        {
            Check("talk.aac", Encoding.ASCII.GetBytes("anything")).Should().BeNull();
        }
    }
}
