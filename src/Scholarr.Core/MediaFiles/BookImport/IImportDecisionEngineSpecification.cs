using Scholarr.Core.DecisionEngine;
using Scholarr.Core.Download;

namespace Scholarr.Core.MediaFiles.BookImport
{
    public interface IImportDecisionEngineSpecification<T>
    {
        Decision IsSatisfiedBy(T item, DownloadClientItem downloadClientItem);
    }
}
