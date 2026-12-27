using System.Data;
using System.Linq;
using System.Text.Json.Nodes;
using Dapper;
using FluentMigrator;
using Scholarr.Common.Extensions;
using Scholarr.Core.Datastore.Migration.Framework;

namespace Scholarr.Core.Datastore.Migration
{
    // A webhook chooses its names now (#129). Those from before keep sending Readarr's names, which
    // the receiving program was set up for.
    [Migration(172)]
    public class webhook_names : ScholarrMigrationBase
    {
        private const int Readarr = 2;

        protected override void MainDbUpgrade()
        {
            Execute.WithConnection(KeepNames);
        }

        private void KeepNames(IDbConnection conn, IDbTransaction tran)
        {
            var webhooks = conn.Query<(int Id, string Settings)>("SELECT \"Id\", \"Settings\" FROM \"Notifications\" WHERE \"Implementation\" = 'Webhook'", transaction: tran).ToList();

            foreach (var (id, settings) in webhooks.Where(w => w.Settings.IsNotNullOrWhiteSpace()))
            {
                var json = JsonNode.Parse(settings).AsObject();
                json["names"] = Readarr;

                conn.Execute("UPDATE \"Notifications\" SET \"Settings\" = @Settings WHERE \"Id\" = @Id", new { Id = id, Settings = json.ToJsonString() }, tran);
            }
        }
    }
}
