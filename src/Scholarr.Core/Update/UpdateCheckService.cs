using System;
using System.Linq;
using NLog;
using Scholarr.Common.EnvironmentInfo;

namespace Scholarr.Core.Update
{
    public interface ICheckUpdateService
    {
        // Null when there is none, when checking is off, or when GitHub can't be reached
        UpdatePackage AvailableUpdate();
    }

    public class CheckUpdateService : ICheckUpdateService
    {
        private readonly IRecentUpdateProvider _recentUpdateProvider;
        private readonly Logger _logger;

        public CheckUpdateService(IRecentUpdateProvider recentUpdateProvider, Logger logger)
        {
            _recentUpdateProvider = recentUpdateProvider;
            _logger = logger;
        }

        public UpdatePackage AvailableUpdate()
        {
            try
            {
                return _recentUpdateProvider.GetRecentUpdatePackages().FirstOrDefault(r => IsNewer(r, BuildInfo.Version, BuildInfo.BuildDateTime));
            }
            catch (Exception e)
            {
                _logger.Debug(e, "Couldn't check for a new release");
                return null;
            }
        }

        // A test build has a made-up last number, such as 0.1.0.28950, which says nothing about v0.1.0.
        // One that was built after the released code was written contains it.
        public static bool IsNewer(UpdatePackage release, Version current, DateTime builtAt)
        {
            return current.Revision > 0 ? release.SourceDate > builtAt : release.Version > current;
        }
    }
}
