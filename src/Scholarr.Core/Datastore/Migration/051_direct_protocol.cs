using FluentMigrator;
using Scholarr.Core.Datastore.Migration.Framework;

namespace Scholarr.Core.Datastore.Migration
{
    // The Direct protocol (#64): delay profiles get a Direct switch (on) and delay (none), keeping
    // the preferred protocol as it was; the Open Access indexer and the Direct download client are
    // added, turned on, so open copies are grabbed with no setup. Both can be turned off or deleted.
    //
    // Numbered 159, not 51: Readarr kept Sonarr's migration 158 (034_cdh_per_downloadclient), which
    // adds the download clients' remove settings, so this must run after it on a new install.
    // Migrations after this one need numbers above 159.
    [Migration(159)]
    public class direct_protocol : ScholarrMigrationBase
    {
        protected override void MainDbUpgrade()
        {
            Alter.Table("DelayProfiles")
                .AddColumn("EnableDirect").AsBoolean().NotNullable().WithDefaultValue(true)
                .AddColumn("DirectDelay").AsInt32().NotNullable().WithDefaultValue(0);

            Execute.Sql(@"INSERT INTO ""Indexers"" (""Name"", ""Implementation"", ""Settings"", ""ConfigContract"", ""EnableRss"", ""EnableAutomaticSearch"", ""EnableInteractiveSearch"", ""Priority"", ""Tags"", ""DownloadClientId"")
                SELECT 'Open Access', 'OpenAccess', '{}', 'OpenAccessSettings', true, true, true, 25, '[]', 0
                WHERE NOT EXISTS (SELECT 1 FROM ""Indexers"" WHERE ""Implementation"" = 'OpenAccess')");

            Execute.Sql(@"INSERT INTO ""DownloadClients"" (""Enable"", ""Name"", ""Implementation"", ""Settings"", ""ConfigContract"", ""Priority"", ""Tags"", ""RemoveCompletedDownloads"", ""RemoveFailedDownloads"")
                SELECT true, 'Direct', 'Direct', '{}', 'DirectSettings', 1, '[]', true, true
                WHERE NOT EXISTS (SELECT 1 FROM ""DownloadClients"" WHERE ""Implementation"" = 'Direct')");
        }
    }
}
