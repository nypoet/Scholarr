using System.Collections.Generic;
using Scholarr.Core.Datastore;
using Scholarr.Core.Messaging.Events;

namespace Scholarr.Core.Notifications.Paperless
{
    public interface IPaperlessDocumentRepository : IBasicRepository<PaperlessDocument>
    {
        List<PaperlessDocument> FindByNotification(int notificationId);
        List<PaperlessDocument> FindByWork(int notificationId, int workId);
    }

    public class PaperlessDocumentRepository : BasicRepository<PaperlessDocument>, IPaperlessDocumentRepository
    {
        public PaperlessDocumentRepository(IMainDatabase database, IEventAggregator eventAggregator)
            : base(database, eventAggregator)
        {
        }

        public List<PaperlessDocument> FindByNotification(int notificationId)
        {
            return Query(d => d.NotificationId == notificationId);
        }

        public List<PaperlessDocument> FindByWork(int notificationId, int workId)
        {
            return Query(d => d.NotificationId == notificationId && d.WorkId == workId);
        }
    }
}
