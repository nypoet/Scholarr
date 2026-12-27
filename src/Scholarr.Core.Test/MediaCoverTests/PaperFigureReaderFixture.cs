using System;
using System.IO;
using System.Text;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using Scholarr.Common.Disk;
using Scholarr.Core.MediaCover;
using Scholarr.Core.Test.Framework;
using SkiaSharp;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Writer;

namespace Scholarr.Core.Test.MediaCoverTests
{
    [TestFixture]
    public class PaperFigureReaderFixture : CoreTest<PaperFigureReader>
    {
        private string _path;

        [SetUp]
        public void Setup()
        {
            _path = Path.Combine(TempFolder, "paper.pdf");
            Mocker.GetMock<IDiskProvider>().Setup(d => d.GetFileSize(It.IsAny<string>())).Returns<string>(p => new FileInfo(p).Length);
        }

        private static byte[] Picture(int width, int height, SKColor color, SKEncodedImageFormat format)
        {
            using var bitmap = new SKBitmap(width, height);
            bitmap.Erase(color);
            using var data = bitmap.Encode(format, 90);

            return data.ToArray();
        }

        private void GivenPdf(Action<PdfDocumentBuilder> build)
        {
            var builder = new PdfDocumentBuilder();
            build(builder);
            File.WriteAllBytes(_path, builder.Build());
        }

        private static SKColor Middle(byte[] jpeg)
        {
            using var bitmap = SKBitmap.Decode(jpeg);

            return bitmap.GetPixel(bitmap.Width / 2, bitmap.Height / 2);
        }

        [Test]
        public void should_take_the_first_good_picture_and_shrink_it()
        {
            GivenPdf(b =>
            {
                b.AddPage(PageSize.A4).AddJpeg(Picture(60, 60, SKColors.Blue, SKEncodedImageFormat.Jpeg), new PdfRectangle(20, 20, 300, 300));
                var page = b.AddPage(PageSize.A4);
                page.AddJpeg(Picture(300, 200, SKColors.Lime, SKEncodedImageFormat.Jpeg), new PdfRectangle(20, 20, 260, 180));
                page.AddJpeg(Picture(1200, 800, SKColors.Red, SKEncodedImageFormat.Jpeg), new PdfRectangle(20, 300, 420, 566));
            });

            var figure = Subject.Read(_path);

            using var bitmap = SKBitmap.Decode(figure);
            bitmap.Width.Should().Be(600);
            bitmap.Height.Should().Be(400);
            Middle(figure).Red.Should().BeGreaterThan(200);
        }

        [Test]
        public void should_count_the_figures_in_order_and_each_once()
        {
            var red = Picture(600, 400, SKColors.Red, SKEncodedImageFormat.Jpeg);
            var blue = Picture(600, 400, SKColors.Blue, SKEncodedImageFormat.Jpeg);

            GivenPdf(b =>
            {
                b.AddPage(PageSize.A4).AddJpeg(red, new PdfRectangle(20, 20, 420, 286));
                b.AddPage(PageSize.A4).AddJpeg(red, new PdfRectangle(20, 20, 420, 286));
                b.AddPage(PageSize.A4).AddJpeg(blue, new PdfRectangle(20, 20, 420, 286));
            });

            var figures = Subject.ReadAll(_path);

            figures.Should().HaveCount(2);
            Subject.Read(_path, 2).Should().Equal(figures[1]);
            Middle(figures[1]).Blue.Should().BeGreaterThan(200);
            Subject.Read(_path, 3).Should().BeNull();
        }

        [Test]
        public void a_picture_on_top_of_its_copy_should_count_once()
        {
            GivenPdf(b =>
            {
                var page = b.AddPage(PageSize.A4);
                page.AddJpeg(Picture(300, 200, SKColors.Blue, SKEncodedImageFormat.Jpeg), new PdfRectangle(23, 24, 423, 290));
                page.AddJpeg(Picture(600, 400, SKColors.Red, SKEncodedImageFormat.Jpeg), new PdfRectangle(20, 20, 420, 286));
                page.AddJpeg(Picture(600, 400, SKColors.Lime, SKEncodedImageFormat.Jpeg), new PdfRectangle(20, 300, 420, 566));
            });

            var figures = Subject.ReadAll(_path);

            // The sharper copy, and the picture next to it
            figures.Should().HaveCount(2);
            Middle(figures[0]).Red.Should().BeGreaterThan(200);
        }

        [Test]
        public void should_read_pictures_that_are_not_jpegs()
        {
            GivenPdf(b => b.AddPage(PageSize.A4).AddPng(Picture(400, 300, SKColors.Red, SKEncodedImageFormat.Png), new PdfRectangle(20, 20, 420, 320)));

            Middle(Subject.Read(_path)).Red.Should().BeGreaterThan(200);
        }

        [Test]
        public void should_find_nothing_without_pictures()
        {
            GivenPdf(b => b.AddPage(PageSize.A4));

            Subject.Read(_path).Should().BeNull();
        }

        // width, height, part of the page, shape
        [TestCase(600, 400, 0.2, 1.5, true)]
        [TestCase(100, 100, 0.2, 1, false, Description = "a small picture blown up")]
        [TestCase(600, 400, 0.01, 1.5, false, Description = "a logo")]
        [TestCase(1200, 1600, 0.98, 0.75, false, Description = "a scan of the page")]
        [TestCase(1200, 160, 0.1, 7.5, false, Description = "a banner")]
        [TestCase(20000, 20000, 0.2, 1, false, Description = "too large to open")]
        [TestCase(int.MaxValue, int.MaxValue, 0.2, 1, false, Description = "an impossible size")]
        public void should_tell_figures_from_other_pictures(int width, int height, double share, double ratio, bool expected)
        {
            PaperFigureReader.IsGood(width, height, share, ratio).Should().Be(expected);
        }

        [TestCase("")]
        [TestCase("not a pdf")]
        [TestCase("%PDF-1.7\n1 0 obj\n<< /Type /Catalog /Pages 1 0 R >>\nendobj\ntrailer << /Root 1 0 R >>\n%%EOF")]
        [TestCase("%PDF-1.4\n1 0 obj<</Type/Catalog/Pages 2 0 R>>endobj\n2 0 obj<</Type/Pages/Kids[]/Count 0>>endobj\n3 0 obj<</Filter/Standard/V 1/R 2/P -44/O<00>/U<00>>>endobj\ntrailer<</Root 1 0 R/Encrypt 3 0 R/ID[<00><00>]>>\n%%EOF", Description = "locked")]
        public void a_broken_pdf_should_give_nothing(string content)
        {
            File.WriteAllText(_path, content, Encoding.Latin1);

            Subject.Read(_path).Should().BeNull();
        }

        [Test]
        public void a_pdf_cut_off_halfway_should_not_be_an_error()
        {
            GivenPdf(b => b.AddPage(PageSize.A4).AddJpeg(Picture(600, 400, SKColors.Red, SKEncodedImageFormat.Jpeg), new PdfRectangle(20, 20, 420, 286)));
            var bytes = File.ReadAllBytes(_path);
            File.WriteAllBytes(_path, bytes.AsSpan(0, bytes.Length / 2).ToArray());

            Subject.Invoking(s => s.Read(_path)).Should().NotThrow();
        }

        [Test]
        public void a_huge_file_should_not_be_opened()
        {
            GivenPdf(b => b.AddPage(PageSize.A4).AddJpeg(Picture(600, 400, SKColors.Red, SKEncodedImageFormat.Jpeg), new PdfRectangle(20, 20, 420, 286)));
            Subject.Read(_path).Should().NotBeNull();

            Mocker.GetMock<IDiskProvider>().Setup(d => d.GetFileSize(It.IsAny<string>())).Returns(PaperFigureReader.MaxFileSize + 1);

            Subject.Read(_path).Should().BeNull();
        }
    }
}
