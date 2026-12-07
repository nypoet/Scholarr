using System;
using System.Collections.Generic;
using NzbDrone.Core.Books;

namespace NzbDrone.Core.MetadataSource
{
    // Placeholder used until real metadata providers (OpenAlex, Crossref, arXiv) are added.
    // It never makes a network request. Searches return nothing; lookups throw
    // MetadataProviderException, which refresh code treats as a temporary failure,
    // so nothing in the library is deleted.
    public class NoMetadataProvider : IProvideAuthorInfo, IProvideBookInfo, ISearchForNewAuthor, ISearchForNewBook, ISearchForNewEntity
    {
        public const string NotConfiguredMessage = "No metadata provider is configured yet";

        public Author GetAuthorInfo(string readarrId, bool useCache = true)
        {
            throw new MetadataProviderException(NotConfiguredMessage);
        }

        public HashSet<string> GetChangedAuthors(DateTime startTime)
        {
            return new HashSet<string>();
        }

        public Tuple<string, Book, List<AuthorMetadata>> GetBookInfo(string id)
        {
            throw new MetadataProviderException(NotConfiguredMessage);
        }

        public List<Author> SearchForNewAuthor(string title)
        {
            return new List<Author>();
        }

        public List<Book> SearchForNewBook(string title, string author, bool getAllEditions = true)
        {
            return new List<Book>();
        }

        public List<Book> SearchByIsbn(string isbn)
        {
            return new List<Book>();
        }

        public List<Book> SearchByAsin(string asin)
        {
            return new List<Book>();
        }

        public List<Book> SearchByGoodreadsBookId(int goodreadsId, bool getAllEditions)
        {
            return new List<Book>();
        }

        public List<object> SearchForNewEntity(string title)
        {
            return new List<object>();
        }
    }
}
