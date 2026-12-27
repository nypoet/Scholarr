using System.Collections.Generic;
using System.Linq;
using Scholarr.Core.Datastore;
using Scholarr.Core.Messaging.Events;

namespace Scholarr.Core.Extras.Files
{
    public interface IExtraFileRepository<TExtraFile> : IBasicRepository<TExtraFile>
        where TExtraFile : ExtraFile, new()
    {
        void DeleteForAuthor(int authorId);
        void DeleteForWork(int authorId, int workId);
        void DeleteForWorkFile(int workFileId);
        List<TExtraFile> GetFilesByAuthor(int authorId);
        List<TExtraFile> GetFilesByWork(int authorId, int workId);
        List<TExtraFile> GetFilesByWorkFile(int workFileId);
        TExtraFile FindByPath(int authorId, string path);
    }

    public class ExtraFileRepository<TExtraFile> : BasicRepository<TExtraFile>, IExtraFileRepository<TExtraFile>
        where TExtraFile : ExtraFile, new()
    {
        public ExtraFileRepository(IMainDatabase database, IEventAggregator eventAggregator)
            : base(database, eventAggregator)
        {
        }

        public void DeleteForAuthor(int authorId)
        {
            Delete(c => c.AuthorId == authorId);
        }

        public void DeleteForWork(int authorId, int workId)
        {
            Delete(c => c.AuthorId == authorId && c.BookId == workId);
        }

        public void DeleteForWorkFile(int workFileId)
        {
            Delete(c => c.BookFileId == workFileId);
        }

        public List<TExtraFile> GetFilesByAuthor(int authorId)
        {
            return Query(c => c.AuthorId == authorId);
        }

        public List<TExtraFile> GetFilesByWork(int authorId, int workId)
        {
            return Query(c => c.AuthorId == authorId && c.BookId == workId);
        }

        public List<TExtraFile> GetFilesByWorkFile(int workFileId)
        {
            return Query(c => c.BookFileId == workFileId);
        }

        public TExtraFile FindByPath(int authorId, string path)
        {
            return Query(c => c.AuthorId == authorId && c.RelativePath == path).SingleOrDefault();
        }
    }
}
