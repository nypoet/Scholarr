using System.IO;
using NUnit.Framework;
using Scholarr.Core.Datastore.Migration.Framework;

namespace Scholarr.Test.Common.Datastore
{
    public static class SqliteDatabase
    {
        public static string GetCachedDb(MigrationType type)
        {
            return Path.Combine(TestContext.CurrentContext.TestDirectory, $"cached_{type}.db");
        }
    }
}
