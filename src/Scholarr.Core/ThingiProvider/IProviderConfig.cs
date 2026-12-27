using Scholarr.Core.Validation;

namespace Scholarr.Core.ThingiProvider
{
    public interface IProviderConfig
    {
        NzbDroneValidationResult Validate();
    }
}
