using FluentMigrator;
using Scholarr.Core.Datastore.Migration.Framework;

namespace Scholarr.Core.Datastore.Migration
{
    // Which document in Paperless-ngx belongs to which PDF (#160)
    [Migration(179)]
    public class paperless : ScholarrMigrationBase
    {
        protected override void MainDbUpgrade()
        {
            Create.TableForModel("PaperlessDocuments")
                .WithColumn("NotificationId").AsInt32().Indexed()
                .WithColumn("Server").AsString()
                .WithColumn("WorkId").AsInt32().Indexed()
                .WithColumn("WorkFileId").AsInt32()
                .WithColumn("TaskId").AsString().Nullable()
                .WithColumn("DocumentId").AsInt32().Nullable();
        }
    }
}
