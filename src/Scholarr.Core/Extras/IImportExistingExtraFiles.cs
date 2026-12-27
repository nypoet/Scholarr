using System.Collections.Generic;
using Scholarr.Core.Books;
using Scholarr.Core.Extras.Files;

namespace Scholarr.Core.Extras
{
    public interface IImportExistingExtraFiles
    {
        int Order { get; }
        IEnumerable<ExtraFile> ProcessFiles(Researcher researcher, List<string> filesOnDisk, List<string> importedFiles);
    }
}
