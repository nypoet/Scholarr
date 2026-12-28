using System.IO;
using System.IO.Abstractions;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using Scholarr.Core.MediaFiles;
using Scholarr.Core.Qualities;
using Scholarr.Core.Test.Framework;
using Scholarr.Test.Common;
using VersOne.Epub.Schema;

namespace Scholarr.Core.Test.MediaFiles.AudioTagServiceFixture
{
    [TestFixture]
    public class EbookTagServiceFixture : CoreTest<EBookTagService>
    {
        [Test]
        public void should_prefer_isbn13()
        {
            var ids = Builder<EpubMetadataIdentifier>
                .CreateListOfSize(2)
                .TheFirst(1)
                .With(x => x.Identifier = "4087738574")
                .TheNext(1)
                .With(x => x.Identifier = "9781455546176")
                .Build()
                .ToList();

            Subject.GetIsbn(ids).Should().Be("9781455546176");
        }

        private IFileInfo Pdf(byte[] content)
        {
            var path = Path.Combine(TempFolder, "paper.pdf");
            File.WriteAllBytes(path, content);

            return new FileSystem().FileInfo.FromFileName(path);
        }

        [Test]
        public void should_read_title_and_researcher_from_a_pdf_pdfsharpcore_cannot_open()
        {
            var tags = Subject.ReadTags(Pdf(TestPdfs.WithLengthInObjectStream("Extrinsic Calibration", "Thaier Hayajneh")));

            tags.WorkTitle.Should().Be("Extrinsic Calibration");
            tags.Authors.Should().Equal("Thaier Hayajneh");
            tags.Quality.QualityDetectionSource.Should().Be(QualityDetectionSource.TagLib);
        }

        [Test]
        public void should_warn_and_return_no_tags_for_a_damaged_pdf()
        {
            var tags = Subject.ReadTags(Pdf(System.Text.Encoding.ASCII.GetBytes("%PDF-1.4\nnot really a pdf")));

            tags.WorkTitle.Should().BeNull();
            tags.Quality.Quality.Should().Be(Quality.PDF);
            tags.Quality.QualityDetectionSource.Should().Be(QualityDetectionSource.Extension);
            ExceptionVerification.ExpectedWarns(1);
        }
    }
}
