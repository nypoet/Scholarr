using System;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Common.Http;
using NzbDrone.Core.Exceptions;
using NzbDrone.Core.MetadataSource;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.MetadataSource
{
    [TestFixture]
    public class NoMetadataProviderFixture : CoreTest<NoMetadataProvider>
    {
        [Test]
        public void searches_should_return_no_results()
        {
            Subject.SearchForNewAuthor("Ada Lovelace").Should().BeEmpty();
            Subject.SearchForNewBook("Sketch of the Analytical Engine", "Ada Lovelace").Should().BeEmpty();
            Subject.SearchByIsbn("9780000000000").Should().BeEmpty();
            Subject.SearchByAsin("B000000000").Should().BeEmpty();
            Subject.SearchByGoodreadsBookId(1, true).Should().BeEmpty();
            Subject.SearchForNewEntity("Ada Lovelace").Should().BeEmpty();
        }

        [Test]
        public void author_lookup_should_fail_as_provider_error_not_as_not_found()
        {
            Action act = () => Subject.GetAuthorInfo("1");

            act.Should().Throw<MetadataProviderException>();
            act.Should().NotThrow<AuthorNotFoundException>();
        }

        [Test]
        public void book_lookup_should_fail_as_provider_error_not_as_not_found()
        {
            Action act = () => Subject.GetBookInfo("1");

            act.Should().Throw<MetadataProviderException>();
            act.Should().NotThrow<BookNotFoundException>();
        }

        [Test]
        public void should_report_no_changed_authors()
        {
            Subject.GetChangedAuthors(DateTime.UtcNow.AddDays(-1)).Should().BeEmpty();
        }

        [Test]
        public void should_not_make_http_requests()
        {
            Subject.SearchForNewAuthor("Ada Lovelace");
            Subject.SearchForNewBook("Sketch of the Analytical Engine", "Ada Lovelace");

            try
            {
                Subject.GetAuthorInfo("1");
            }
            catch (MetadataProviderException)
            {
            }

            Mocker.GetMock<IHttpClient>().VerifyNoOtherCalls();
        }
    }
}
