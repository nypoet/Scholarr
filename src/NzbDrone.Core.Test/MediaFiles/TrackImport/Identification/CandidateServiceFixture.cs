using System.Collections.Generic;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Books;
using NzbDrone.Core.MediaFiles.BookImport.Identification;
using NzbDrone.Core.MetadataSource;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.MediaFiles.BookImport.Identification
{
    [TestFixture]
    public class CandidateServiceFixture : CoreTest<CandidateService>
    {
        [Test]
        public void should_not_throw_on_metadata_provider_exception()
        {
            Mocker.GetMock<ISearchForNewBook>()
                .Setup(s => s.SearchForNewBook(It.IsAny<string>(), It.IsAny<string>(), true))
                .Throws(new MetadataProviderException("Bad search"));

            var edition = new LocalEdition
            {
                LocalBooks = new List<LocalBook>
                {
                    new LocalBook
                    {
                        FileTrackInfo = new ParsedTrackInfo
                        {
                            Authors = new List<string> { "Author" },
                            BookTitle = "Book"
                        }
                    }
                }
            };

            Subject.GetRemoteCandidates(edition, null).Should().BeEmpty();
        }

        private static LocalEdition Edition(ParsedTrackInfo info) => new ()
        {
            LocalBooks = new List<LocalBook> { new LocalBook { FileTrackInfo = info } }
        };

        private static Book Work(string id) => new ()
        {
            ForeignBookId = id,
            Editions = new List<Edition> { new Edition { ForeignEditionId = id, Monitored = true } }
        };

        [Test]
        public void should_find_a_file_by_its_openalex_id_or_doi()
        {
            Mocker.GetMock<ISearchForNewBook>().Setup(s => s.SearchByOpenAlexId("W7240051353")).Returns(new List<Book> { Work("W7240051353") });
            Mocker.GetMock<ISearchForNewBook>().Setup(s => s.SearchByDoi("10.3390/fi17120554")).Returns(new List<Book> { Work("W4416000000") });

            Subject.GetRemoteCandidates(Edition(new ParsedTrackInfo { OpenAlexId = "W7240051353" }), null)
                .Should().ContainSingle(c => c.Edition.ForeignEditionId == "W7240051353");

            Subject.GetRemoteCandidates(Edition(new ParsedTrackInfo { Doi = "10.3390/fi17120554" }), null)
                .Should().ContainSingle(c => c.Edition.ForeignEditionId == "W4416000000");

            Mocker.GetMock<ISearchForNewBook>().Verify(s => s.SearchForNewBook(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<bool>()), Times.Never());
        }

        [Test]
        public void should_not_throw_when_the_doi_search_fails()
        {
            Mocker.GetMock<ISearchForNewBook>().Setup(s => s.SearchByDoi(It.IsAny<string>())).Throws(new MetadataProviderException("Bad search"));

            Subject.GetRemoteCandidates(Edition(new ParsedTrackInfo { Doi = "10.3390/fi17120554" }), null).Should().BeEmpty();
        }
    }
}
