using System.Net;
using System.Threading;
using System.Threading.Tasks;

namespace NzbDrone.Common.Http.Egress
{
    public interface IEgressResolver
    {
        Task<IPAddress[]> ResolveAsync(string host, CancellationToken cancellationToken);
    }

    public class DnsEgressResolver : IEgressResolver
    {
        public Task<IPAddress[]> ResolveAsync(string host, CancellationToken cancellationToken)
        {
            return Dns.GetHostAddressesAsync(host, cancellationToken);
        }
    }
}
