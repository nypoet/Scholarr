using System.Linq;
using Scholarr.Common.Disk;
using Scholarr.Core.Books;
using Scholarr.Core.Localization;

namespace Scholarr.Core.HealthCheck.Checks
{
    public class MountCheck : HealthCheckBase
    {
        private readonly IDiskProvider _diskProvider;
        private readonly IAuthorService _authorService;

        public MountCheck(IDiskProvider diskProvider, IAuthorService authorService, ILocalizationService localizationService)
            : base(localizationService)
        {
            _diskProvider = diskProvider;
            _authorService = authorService;
        }

        public override HealthCheck Check()
        {
            // Not best for optimization but due to possible symlinks and junctions, we get mounts based on series path so internals can handle mount resolution.
            var mounts = _authorService.AllAuthorPaths()
                                      .Select(p => _diskProvider.GetMount(p.Value))
                                      .Where(m => m != null && m.MountOptions != null && m.MountOptions.IsReadOnly)
                                      .DistinctBy(m => m.RootDirectory)
                                      .ToList();

            if (mounts.Any())
            {
                return new HealthCheck(GetType(), HealthCheckResult.Error, _localizationService.GetLocalizedString("MountCheckMessage") + string.Join(", ", mounts.Select(m => m.Name)), "#researcher-folder-is-read-only");
            }

            return new HealthCheck(GetType());
        }
    }
}
