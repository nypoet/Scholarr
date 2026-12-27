using FluentAssertions;
using NUnit.Framework;
using Scholarr.Core.MediaFiles.WorkImport.Aggregation.Aggregators;
using Scholarr.Core.Parser.Model;
using Scholarr.Core.Qualities;
using Scholarr.Core.Test.Framework;

namespace Scholarr.Core.Test.MediaFiles.TrackImport.Aggregation
{
    [TestFixture]
    public class AggregateQualityFixture : CoreTest<AggregateQuality>
    {
        private static ParsedTrackInfo Info(Quality quality, int version = 1)
        {
            return new ParsedTrackInfo { Quality = new QualityModel(quality, new Revision(version: version)) };
        }

        [Test]
        public void file_quality_should_win()
        {
            var track = new LocalWork { FileTrackInfo = Info(Quality.EPUB), DownloadClientWorkInfo = new ParsedWorkInfo { Quality = new QualityModel(Quality.PublishedPDF) } };

            Subject.Aggregate(track, false).Quality.Quality.Should().Be(Quality.EPUB);
        }

        // #64: a Direct download's title names the version; the PDF itself doesn't
        [Test]
        public void unknown_pdf_version_should_take_the_version_from_the_download()
        {
            var track = new LocalWork { FileTrackInfo = Info(Quality.PDF), DownloadClientWorkInfo = new ParsedWorkInfo { Quality = new QualityModel(Quality.PreprintPDF, new Revision(version: 3)) } };

            var quality = Subject.Aggregate(track, false).Quality;

            quality.Quality.Should().Be(Quality.PreprintPDF);
            quality.Revision.Version.Should().Be(3);
        }

        [Test]
        public void a_known_pdf_version_should_not_be_replaced()
        {
            var track = new LocalWork { FileTrackInfo = Info(Quality.AcceptedPDF), DownloadClientWorkInfo = new ParsedWorkInfo { Quality = new QualityModel(Quality.PublishedPDF) } };

            Subject.Aggregate(track, false).Quality.Quality.Should().Be(Quality.AcceptedPDF);
        }

        [Test]
        public void unknown_pdf_should_stay_unknown_when_nothing_says_more()
        {
            var track = new LocalWork { FileTrackInfo = Info(Quality.PDF), DownloadClientWorkInfo = new ParsedWorkInfo { Quality = new QualityModel(Quality.PDF) } };

            Subject.Aggregate(track, false).Quality.Quality.Should().Be(Quality.PDF);
        }
    }
}
