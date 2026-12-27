using Scholarr.Core.DecisionEngine;
using Scholarr.Core.Download;

namespace Scholarr.Core.MediaFiles.WorkImport
{
    public interface IImportDecisionEngineSpecification<T>
    {
        Decision IsSatisfiedBy(T item, DownloadClientItem downloadClientItem);
    }
}
