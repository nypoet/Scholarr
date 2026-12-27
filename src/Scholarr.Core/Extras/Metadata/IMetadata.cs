using System.Collections.Generic;
using Scholarr.Core.Books;
using Scholarr.Core.Extras.Metadata.Files;
using Scholarr.Core.MediaFiles;
using Scholarr.Core.ThingiProvider;

namespace Scholarr.Core.Extras.Metadata
{
    public interface IMetadata : IProvider
    {
        string GetFilenameAfterMove(Author author, WorkFile workFile, MetadataFile metadataFile);
        string GetFilenameAfterMove(Author author, string workPath, MetadataFile metadataFile);
        MetadataFile FindMetadataFile(Author author, string path);
        MetadataFileResult AuthorMetadata(Author author);
        MetadataFileResult WorkMetadata(Author author, WorkFile workFile);
        List<ImageFileResult> AuthorImages(Author author);
        List<ImageFileResult> WorkImages(Author author, WorkFile workFile);
    }
}
