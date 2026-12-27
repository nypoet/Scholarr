using System;
using System.Collections.Generic;
using FizzWare.NBuilder;
using FluentAssertions;
using FluentValidation;
using Moq;
using NUnit.Framework;
using Scholarr.Core.Books;
using Scholarr.Core.Exceptions;
using Scholarr.Core.MetadataSource;
using Scholarr.Core.Organizer;
using Scholarr.Core.Test.Framework;
using Scholarr.Test.Common;

namespace Scholarr.Core.Test.MusicTests
{
    [TestFixture]
    public class AddBookFixture : CoreTest<AddBookService>
    {
        private Author _fakeAuthor;
        private Book _fakeBook;

        [SetUp]
        public void Setup()
        {
            _fakeAuthor = Builder<Author>
                .CreateNew()
                .With(s => s.Path = null)
                .With(s => s.Metadata = Builder<AuthorMetadata>.CreateNew().Build())
                .Build();
        }

        private void GivenValidBook(string bookId, string editionId)
        {
            _fakeBook = Builder<Book>
                .CreateNew()
                .With(x => x.Editions = Builder<Edition>
                      .CreateListOfSize(1)
                      .TheFirst(1)
                      .With(e => e.ForeignEditionId = editionId)
                      .With(e => e.Monitored = true)
                      .BuildList())
                .Build();

            Mocker.GetMock<IProvideBookInfo>()
                .Setup(s => s.GetBookInfo(bookId))
                .Returns(Tuple.Create(_fakeAuthor.Metadata.Value.ForeignAuthorId,
                                      _fakeBook,
                                      new List<AuthorMetadata> { _fakeAuthor.Metadata.Value }));

            Mocker.GetMock<IAddAuthorService>()
                .Setup(s => s.AddAuthor(It.IsAny<Author>(), It.IsAny<bool>()))
                .Returns(_fakeAuthor);
        }

        private void GivenValidPath()
        {
            Mocker.GetMock<IBuildFileNames>()
                  .Setup(s => s.GetAuthorFolder(It.IsAny<Author>(), null))
                  .Returns<Author, NamingConfig>((c, n) => c.Name);
        }

        private Book BookToAdd(string editionId, string bookId, string authorId)
        {
            return new Book
            {
                ForeignBookId = bookId,
                Editions = new List<Edition>
                {
                    new Edition
                    {
                        ForeignEditionId = editionId,
                        Monitored = true
                    }
                },
                AuthorMetadata = new AuthorMetadata
                {
                    ForeignAuthorId = authorId
                }
            };
        }

        [Test]
        public void should_be_able_to_add_a_book_without_passing_in_name()
        {
            var newBook = BookToAdd("edition", "book", "author");

            GivenValidBook("book", "edition");
            GivenValidPath();

            var book = Subject.AddBook(newBook);

            book.Title.Should().Be(_fakeBook.Title);
        }

        // An import list may name only the work (#102)
        [Test]
        public void should_keep_the_default_version_when_none_is_given()
        {
            var newBook = BookToAdd("edition", "book", "author");
            newBook.Editions = new List<Edition>();

            GivenValidBook("book", "edition");
            GivenValidPath();

            Subject.AddBook(newBook).Editions.Value.Should().ContainSingle(e => e.Monitored && e.ForeignEditionId == "edition");
        }

        private Book NamedBook()
        {
            var book = BookToAdd("W2", "W1", "A5059809226");
            book.Title = "A survey of wireless sensor network security";
            book.AuthorMetadata.Value.Name = "Thaier S. Hayajneh";
            book.Author = new Author { Metadata = book.AuthorMetadata.Value };

            Mocker.GetMock<IAddAuthorService>()
                .Setup(s => s.AddAuthor(It.IsAny<Author>(), It.IsAny<bool>()))
                .Returns(_fakeAuthor);

            return book;
        }

        [Test]
        public void should_add_a_named_book_at_once_without_asking_the_provider()
        {
            var book = Subject.AddBook(NamedBook());

            book.Title.Should().Be("A survey of wireless sensor network security");
            book.CleanTitle.Should().NotBeNullOrWhiteSpace();
            book.TitleSlug.Should().Be("W1");
            book.Editions.Value.Should().ContainSingle(e => e.Monitored && e.ManualAdd);
            book.AuthorMetadataId.Should().Be(_fakeAuthor.AuthorMetadataId);

            Mocker.GetMock<IProvideBookInfo>().Verify(s => s.GetBookInfo(It.IsAny<string>()), Times.Never());
            Mocker.GetMock<IAddAuthorService>().Verify(s => s.AddAuthor(It.Is<Author>(a => a.Metadata.Value.ForeignAuthorId == "A5059809226"), false), Times.Once());
            Mocker.GetMock<IBookService>().Verify(s => s.AddBook(book, true), Times.Once());
        }

        [Test]
        public void should_add_a_named_book_when_the_provider_is_unavailable()
        {
            Mocker.GetMock<IProvideBookInfo>()
                .Setup(s => s.GetBookInfo(It.IsAny<string>()))
                .Throws(new MetadataProviderException("OpenAlex is unavailable"));

            Subject.AddBook(NamedBook()).ForeignBookId.Should().Be("W1");
        }

        [Test]
        public void should_throw_if_book_cannot_be_found()
        {
            var newBook = BookToAdd("edition", "book", "author");

            Mocker.GetMock<IProvideBookInfo>()
                  .Setup(s => s.GetBookInfo("book"))
                  .Throws(new BookNotFoundException("edition"));

            Assert.Throws<ValidationException>(() => Subject.AddBook(newBook));

            ExceptionVerification.ExpectedErrors(1);
        }
    }
}
