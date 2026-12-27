using System;
using System.Collections.Generic;

namespace Scholarr.Common.ApiNames
{
    // Readarr's names, which /api/v1 keeps for other programs, and the names /api/v2 uses (#54).
    // This is the only list; V2NamesFixture checks that it covers everything v1 has.
    public static class V1Names
    {
        // JSON fields and query parameters. "version" already means other things, so an edition on its
        // own is a workVersion.
        public static readonly IReadOnlyDictionary<string, string> Fields = new Dictionary<string, string>
        {
            { "addNewAuthors", "addNewResearchers" },
            { "anyEditionOk", "anyVersionOk" },
            { "areNewAuthors", "areNewResearchers" },
            { "author", "researcher" },
            { "authorFolderFormat", "researcherFolderFormat" },
            { "authorFolderExample", "researcherFolderExample" },
            { "authorId", "researcherId" },
            { "authorIds", "researcherIds" },
            { "authorMBId", "researcherMBId" },
            { "authorMetadata", "researcherMetadata" },
            { "authorMetadataId", "researcherMetadataId" },
            { "authorName", "researcherName" },
            { "authorNameLastFirst", "researcherNameLastFirst" },
            { "authorTitle", "researcherTitle" },
            { "authorTitleInfo", "researcherTitleInfo" },
            { "autoUnmonitorPreviouslyDownloadedBooks", "autoUnmonitorPreviouslyDownloadedWorks" },
            { "availableBookCount", "availableWorkCount" },
            { "book", "work" },
            { "bookCount", "workCount" },
            { "bookFile", "workFile" },
            { "bookFileCount", "workFileCount" },
            { "bookFileId", "workFileId" },
            { "bookFileIds", "workFileIds" },
            { "bookFiles", "workFiles" },
            { "bookId", "workId" },
            { "bookIds", "workIds" },
            { "bookMBId", "workMBId" },
            { "bookTitle", "workTitle" },
            { "books", "works" },
            { "booksToMonitor", "worksToMonitor" },
            { "edition", "workVersion" },
            { "editionId", "versionId" },
            { "editions", "versions" },
            { "foreignAuthorId", "foreignResearcherId" },
            { "foreignBookId", "foreignWorkId" },
            { "foreignEditionId", "foreignVersionId" },
            { "foreignSeriesId", "foreignCollectionId" },
            { "homeAuthorId", "homeResearcherId" },
            { "includeAllAuthorBooks", "includeAllResearcherWorks" },
            { "includeAuthor", "includeResearcher" },
            { "includeAuthorName", "includeResearcherName" },
            { "includeBook", "includeWork" },
            { "includeBookImages", "includeWorkImages" },
            { "includeBookTitle", "includeWorkTitle" },
            { "includeUnknownAuthorItems", "includeUnknownResearcherItems" },
            { "isNewAuthor", "isNewResearcher" },
            { "lastBook", "lastWork" },
            { "nextBook", "nextWork" },
            { "multiPartBookExample", "multiPartWorkExample" },
            { "onAuthorAdded", "onResearcherAdded" },
            { "onAuthorDelete", "onResearcherDelete" },
            { "onBookDelete", "onWorkDelete" },
            { "onBookFileDelete", "onWorkFileDelete" },
            { "onBookFileDeleteForUpgrade", "onWorkFileDeleteForUpgrade" },
            { "onBookRetag", "onWorkRetag" },
            { "parsedBookInfo", "parsedWorkInfo" },
            { "percentOfBooks", "percentOfWorks" },
            { "relatedBooks", "relatedWorks" },
            { "renameBooks", "renameWorks" },
            { "renamedBookFiles", "renamedWorkFiles" },
            { "searchForMissingBooks", "searchForMissingWorks" },
            { "searchForNewBook", "searchForNewWork" },
            { "series", "collection" },
            { "seriesId", "collectionId" },
            { "seriesIndex", "collectionIndex" },
            { "seriesLinks", "collectionLinks" },
            { "seriesPosition", "collectionPosition" },
            { "seriesTitle", "collectionTitle" },
            { "sharedBooks", "sharedWorks" },
            { "singleBookExample", "singleWorkExample" },
            { "skipSeriesSecondary", "skipCollectionSecondary" },
            { "standardBookFormat", "standardWorkFormat" },
            { "supportsOnAuthorAdded", "supportsOnResearcherAdded" },
            { "supportsOnAuthorDelete", "supportsOnResearcherDelete" },
            { "supportsOnBookDelete", "supportsOnWorkDelete" },
            { "supportsOnBookFileDelete", "supportsOnWorkFileDelete" },
            { "supportsOnBookFileDeleteForUpgrade", "supportsOnWorkFileDeleteForUpgrade" },
            { "supportsOnBookRetag", "supportsOnWorkRetag" },
            { "totalBookCount", "totalWorkCount" }
        };

        // Right as they are: a paper's own authors, the program's packager and e-books. The one list
        // of researchers called "authors" (Monitoring) is "researchers" in v2.
        public static readonly IReadOnlyCollection<string> Kept = new[]
        {
            "authors", "authorsTruncated", "workAuthors", "workAuthorsTruncated", "packageAuthor", "isEbook"
        };

        // Values of the fields in ValueFields
        public static readonly IReadOnlyDictionary<string, string> Values = new Dictionary<string, string>
        {
            // Webhook events
            { "AuthorAdded", "ResearcherAdded" },
            { "AuthorDelete", "ResearcherDelete" },
            { "BookDelete", "WorkDelete" },
            { "BookFileDelete", "WorkFileDelete" },

            // The API's
            { "bookFileDeleted", "workFileDeleted" },
            { "bookFileImported", "workFileImported" },
            { "bookFileRenamed", "workFileRenamed" },
            { "bookFileRetagged", "workFileRetagged" },
            { "bookImportIncomplete", "workImportIncomplete" },
            { "bookReleaseDate", "workReleaseDate" },
            { "entireAuthor", "entireResearcher" },
            { "specificBook", "specificWork" }
        };

        public static readonly IReadOnlyCollection<string> ValueFields = new[] { "eventType", "fileDate", "shouldMonitor" };

        public static readonly IReadOnlyDictionary<string, string> Commands = new Dictionary<string, string>
        {
            { "AuthorSearch", "ResearcherSearch" },
            { "BookSearch", "WorkSearch" },
            { "BulkMoveAuthor", "BulkMoveResearcher" },
            { "BulkRefreshAuthor", "BulkRefreshResearcher" },
            { "BulkRefreshBook", "BulkRefreshWork" },
            { "CutoffUnmetBookSearch", "CutoffUnmetWorkSearch" },
            { "DownloadedBooksScan", "DownloadedWorksScan" },
            { "MissingBookSearch", "MissingWorkSearch" },
            { "MoveAuthor", "MoveResearcher" },
            { "RefreshAuthor", "RefreshResearcher" },
            { "RefreshBook", "RefreshWork" },
            { "RenameAuthor", "RenameResearcher" }
        };

        // In sort keys, such as books.title
        public static readonly IReadOnlyDictionary<string, string> Tables = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "AuthorMetadata", "ResearcherMetadata" },
            { "Authors", "Researchers" },
            { "BookFiles", "WorkFiles" },
            { "Books", "Works" },
            { "Editions", "WorkVersions" },
            { "Series", "Collections" },
            { "SeriesBookLink", "CollectionWorkLink" }
        };

        // Parts of addresses
        public static readonly IReadOnlyDictionary<string, string> Routes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "author", "researcher" },
            { "book", "work" },
            { "bookfile", "workfile" },
            { "bookshelf", "monitoring" },
            { "edition", "version" },
            { "series", "collection" }
        };
    }
}
