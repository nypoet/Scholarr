using System.Collections.Generic;
using System.Linq;
using Scholarr.Core.Datastore;
using Scholarr.Core.Messaging.Events;

namespace Scholarr.Core.Extras.Files
{
    public interface IExtraFileRepository<TExtraFile> : IBasicRepository<TExtraFile>
        where TExtraFile : ExtraFile, new()
    {
        void DeleteForResearcher(int researcherId);
        void DeleteForWork(int researcherId, int workId);
        void DeleteForWorkFile(int workFileId);
        List<TExtraFile> GetFilesByResearcher(int researcherId);
        List<TExtraFile> GetFilesByWork(int researcherId, int workId);
        List<TExtraFile> GetFilesByWorkFile(int workFileId);
        TExtraFile FindByPath(int researcherId, string path);
    }

    public class ExtraFileRepository<TExtraFile> : BasicRepository<TExtraFile>, IExtraFileRepository<TExtraFile>
        where TExtraFile : ExtraFile, new()
    {
        public ExtraFileRepository(IMainDatabase database, IEventAggregator eventAggregator)
            : base(database, eventAggregator)
        {
        }

        public void DeleteForResearcher(int researcherId)
        {
            Delete(c => c.ResearcherId == researcherId);
        }

        public void DeleteForWork(int researcherId, int workId)
        {
            Delete(c => c.ResearcherId == researcherId && c.WorkId == workId);
        }

        public void DeleteForWorkFile(int workFileId)
        {
            Delete(c => c.WorkFileId == workFileId);
        }

        public List<TExtraFile> GetFilesByResearcher(int researcherId)
        {
            return Query(c => c.ResearcherId == researcherId);
        }

        public List<TExtraFile> GetFilesByWork(int researcherId, int workId)
        {
            return Query(c => c.ResearcherId == researcherId && c.WorkId == workId);
        }

        public List<TExtraFile> GetFilesByWorkFile(int workFileId)
        {
            return Query(c => c.WorkFileId == workFileId);
        }

        public TExtraFile FindByPath(int researcherId, string path)
        {
            return Query(c => c.ResearcherId == researcherId && c.RelativePath == path).SingleOrDefault();
        }
    }
}
