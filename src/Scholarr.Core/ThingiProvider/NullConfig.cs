using Scholarr.Core.Validation;

namespace Scholarr.Core.ThingiProvider
{
    public class NullConfig : IProviderConfig
    {
        public static readonly NullConfig Instance = new NullConfig();

        public ScholarrValidationResult Validate()
        {
            return new ScholarrValidationResult();
        }
    }
}
