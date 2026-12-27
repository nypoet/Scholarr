using Scholarr.Core.ThingiProvider;

namespace Scholarr.Core.ImportLists
{
    public interface IImportListSettings : IProviderConfig
    {
        string BaseUrl { get; set; }
    }
}
