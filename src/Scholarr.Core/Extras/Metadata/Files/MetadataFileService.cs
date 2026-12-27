using NLog;
using Scholarr.Common.Disk;
using Scholarr.Core.Books;
using Scholarr.Core.Extras.Files;
using Scholarr.Core.MediaFiles;

namespace Scholarr.Core.Extras.Metadata.Files
{
    public interface IMetadataFileService : IExtraFileService<MetadataFile>
    {
    }

    public class MetadataFileService : ExtraFileService<MetadataFile>, IMetadataFileService
    {
        public MetadataFileService(IExtraFileRepository<MetadataFile> repository, IResearcherService researcherService, IDiskProvider diskProvider, IRecycleBinProvider recycleBinProvider, Logger logger)
            : base(repository, researcherService, diskProvider, recycleBinProvider, logger)
        {
        }
    }
}
