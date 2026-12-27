using Scholarr.Common.Exceptions;

namespace Scholarr.Core.ThingiProvider
{
    public class ConfigContractNotFoundException : ScholarrException
    {
        public ConfigContractNotFoundException(string contract)
            : base("Couldn't find config contract " + contract)
        {
        }
    }
}
