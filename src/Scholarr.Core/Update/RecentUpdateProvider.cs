using System.Collections.Generic;
using Scholarr.Core.Configuration;

namespace Scholarr.Core.Update
{
    public interface IRecentUpdateProvider
    {
        List<UpdatePackage> GetRecentUpdatePackages();
    }

    public class RecentUpdateProvider : IRecentUpdateProvider
    {
        private readonly IConfigFileProvider _configFileProvider;
        private readonly IUpdatePackageProvider _updatePackageProvider;

        public RecentUpdateProvider(IConfigFileProvider configFileProvider, IUpdatePackageProvider updatePackageProvider)
        {
            _configFileProvider = configFileProvider;
            _updatePackageProvider = updatePackageProvider;
        }

        public List<UpdatePackage> GetRecentUpdatePackages()
        {
            return _configFileProvider.CheckForUpdates ? _updatePackageProvider.GetReleases() : new List<UpdatePackage>();
        }
    }
}
