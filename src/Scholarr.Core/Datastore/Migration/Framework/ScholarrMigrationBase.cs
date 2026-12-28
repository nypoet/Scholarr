using System;
using FluentMigrator;
using NLog;
using Scholarr.Common.Instrumentation;

namespace Scholarr.Core.Datastore.Migration.Framework
{
    public abstract class ScholarrMigrationBase : FluentMigrator.Migration
    {
        protected readonly Logger _logger;

        protected ScholarrMigrationBase()
        {
            _logger = ScholarrLogger.GetLogger(this);
        }

        protected virtual void MainDbUpgrade()
        {
        }

        protected virtual void LogDbUpgrade()
        {
        }

        protected virtual void CacheDbUpgrade()
        {
        }

        public int Version
        {
            get
            {
                var migrationAttribute = (MigrationAttribute)Attribute.GetCustomAttribute(GetType(), typeof(MigrationAttribute));
                return (int)migrationAttribute.Version;
            }
        }

        public override void Up()
        {
            if (MigrationContext.Current.BeforeMigration != null)
            {
                MigrationContext.Current.BeforeMigration(this);
            }

            switch (MigrationContext.Current.MigrationType)
            {
                case MigrationType.Main:
                    LogMigrationMessage(MigrationType.Main);
                    MainDbUpgrade();
                    return;
                case MigrationType.Log:
                    LogMigrationMessage(MigrationType.Log);
                    LogDbUpgrade();
                    return;
                case MigrationType.Cache:
                    _logger.Info("Starting migration to " + Version);
                    CacheDbUpgrade();
                    return;

                default:
                    LogMigrationMessage(MigrationType.Log);
                    LogDbUpgrade();

                    LogMigrationMessage(MigrationType.Main);
                    MainDbUpgrade();
                    return;
            }
        }

        public override void Down()
        {
            throw new NotImplementedException();
        }

        private void LogMigrationMessage(MigrationType type)
        {
            _logger.Log(MigrationContext.Current.Quietly ? LogLevel.Trace : LogLevel.Info, "Starting migration of {0} DB to {1}", type.ToString(), Version);
        }
    }
}
