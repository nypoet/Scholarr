using System.Collections.Generic;
using Scholarr.Core.Books;
using Scholarr.Core.Extras.Metadata.Files;
using Scholarr.Core.MediaFiles;
using Scholarr.Core.ThingiProvider;

namespace Scholarr.Core.Extras.Metadata
{
    public interface IMetadata : IProvider
    {
        string GetFilenameAfterMove(Researcher researcher, WorkFile workFile, MetadataFile metadataFile);
        string GetFilenameAfterMove(Researcher researcher, string workPath, MetadataFile metadataFile);
        MetadataFile FindMetadataFile(Researcher researcher, string path);
        MetadataFileResult ResearcherMetadata(Researcher researcher);
        MetadataFileResult WorkMetadata(Researcher researcher, WorkFile workFile);
        List<ImageFileResult> ResearcherImages(Researcher researcher);
        List<ImageFileResult> WorkImages(Researcher researcher, WorkFile workFile);
    }
}
