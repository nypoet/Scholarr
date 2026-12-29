using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using Scholarr.Core.Books;
using Scholarr.Core.Housekeeping.Housekeepers;
using Scholarr.Core.Notifications;
using Scholarr.Core.Notifications.Paperless;
using Scholarr.Core.Test.Framework;

namespace Scholarr.Core.Test.Housekeeping.Housekeepers
{
    [TestFixture]
    public class CleanupOrphanedPaperlessDocumentsFixture : DbTest<CleanupOrphanedPaperlessDocuments, PaperlessDocument>
    {
        [TestCase(true, true, 1)]
        [TestCase(true, false, 0)]
        [TestCase(false, true, 0)]
        public void should_keep_only_what_has_a_connection_and_a_work(bool hasConnection, bool hasWork, int left)
        {
            var connection = Builder<NotificationDefinition>.CreateNew().With(n => n.Settings = new PaperlessSettings()).BuildNew();
            var work = Builder<Work>.CreateNew().BuildNew();

            if (hasConnection)
            {
                Db.Insert(connection);
            }

            if (hasWork)
            {
                Db.Insert(work);
            }

            Db.Insert(new PaperlessDocument { NotificationId = connection.Id, WorkId = work.Id, WorkFileId = 1, Server = "http://paperless" });

            Subject.Clean();

            AllStoredModels.Should().HaveCount(left);
        }
    }
}
