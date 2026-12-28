using Scholarr.Common.Disk;
using Scholarr.Common.EnvironmentInfo;
using Scholarr.Core.Backup;
using Scholarr.Core.Localization;

namespace Scholarr.Core.HealthCheck.Checks
{
    // The restore runs while Scholarr starts, when nothing but the log file can say that it failed (#149)
    public class RestoreFailedCheck : HealthCheckBase
    {
        private readonly IAppFolderInfo _appFolderInfo;
        private readonly IDiskProvider _diskProvider;

        public RestoreFailedCheck(IAppFolderInfo appFolderInfo, IDiskProvider diskProvider, ILocalizationService localizationService)
            : base(localizationService)
        {
            _appFolderInfo = appFolderInfo;
            _diskProvider = diskProvider;
        }

        public override HealthCheck Check()
        {
            var failed = PostgresRestore.FailedPath(_appFolderInfo);

            if (_diskProvider.FileExists(failed))
            {
                return new HealthCheck(GetType(), HealthCheckResult.Warning, string.Format(_localizationService.GetLocalizedString("RestoreFailedHealthCheck"), failed), "#restoring-a-backup-failed");
            }

            return new HealthCheck(GetType());
        }
    }
}
