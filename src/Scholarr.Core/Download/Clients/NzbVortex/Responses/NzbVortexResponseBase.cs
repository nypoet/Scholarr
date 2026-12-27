using Newtonsoft.Json;
using Scholarr.Core.Download.Clients.NzbVortex.JsonConverters;

namespace Scholarr.Core.Download.Clients.NzbVortex.Responses
{
    public class NzbVortexResponseBase
    {
        [JsonConverter(typeof(NzbVortexResultTypeConverter))]
        public NzbVortexResultType Result { get; set; }
    }
}
