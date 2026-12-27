using NLog;
using Scholarr.Common.Disk;
using Scholarr.Core.Books;
using Scholarr.Core.Extras.Files;
using Scholarr.Core.MediaFiles;

namespace Scholarr.Core.Extras.Others
{
    public interface IOtherExtraFileService : IExtraFileService<OtherExtraFile>
    {
    }

    public class OtherExtraFileService : ExtraFileService<OtherExtraFile>, IOtherExtraFileService
    {
        public OtherExtraFileService(IExtraFileRepository<OtherExtraFile> repository, IResearcherService researcherService, IDiskProvider diskProvider, IRecycleBinProvider recycleBinProvider, Logger logger)
            : base(repository, researcherService, diskProvider, recycleBinProvider, logger)
        {
        }
    }
}
