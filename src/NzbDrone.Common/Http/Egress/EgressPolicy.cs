using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;

namespace NzbDrone.Common.Http.Egress
{
    public interface IEgressPolicy
    {
        // Null when the address may be reached; otherwise what kind of address it is
        string RefusalReason(IPAddress address);
    }

    // Links found in metadata may only reach public internet addresses (#63, docs/egress.md).
    // Everything else is refused: private networks, the Scholarr host itself, link-local and
    // cloud-metadata addresses, and the special-purpose ranges, including IPv4 addresses
    // written inside IPv6 ones.
    public class EgressPolicy : IEgressPolicy
    {
        private static readonly List<(AddressRange Range, string Reason)> BlockedV4 = new ()
        {
            (new AddressRange("0.0.0.0/8"), "unspecified"),
            (new AddressRange("10.0.0.0/8"), "private network"),
            (new AddressRange("100.64.0.0/10"), "carrier-grade NAT"),
            (new AddressRange("127.0.0.0/8"), "loopback"),
            (new AddressRange("169.254.0.0/16"), "link-local or cloud metadata"),
            (new AddressRange("172.16.0.0/12"), "private network"),
            (new AddressRange("192.0.0.0/24"), "special-purpose"),
            (new AddressRange("192.0.2.0/24"), "documentation"),
            (new AddressRange("192.88.99.0/24"), "special-purpose"),
            (new AddressRange("192.168.0.0/16"), "private network"),
            (new AddressRange("198.18.0.0/15"), "benchmarking"),
            (new AddressRange("198.51.100.0/24"), "documentation"),
            (new AddressRange("203.0.113.0/24"), "documentation"),
            (new AddressRange("224.0.0.0/4"), "multicast"),
            (new AddressRange("240.0.0.0/4"), "reserved or broadcast")
        };

        private static readonly AddressRange GlobalUnicastV6 = new ("2000::/3");
        private static readonly AddressRange Nat64 = new ("64:ff9b::/96");

        private static readonly List<(AddressRange Range, string Reason)> BlockedV6 = new ()
        {
            (new AddressRange("2001::/23"), "special-purpose"),
            (new AddressRange("2001:db8::/32"), "documentation"),
            (new AddressRange("2002::/16"), "6to4"),
            (new AddressRange("3fff::/20"), "documentation")
        };

        public string RefusalReason(IPAddress address)
        {
            if (address.IsIPv4MappedToIPv6)
            {
                address = address.MapToIPv4();
            }

            if (address.AddressFamily == AddressFamily.InterNetwork)
            {
                return BlockedV4.FirstOrDefault(b => b.Range.Contains(address)).Reason;
            }

            if (address.AddressFamily != AddressFamily.InterNetworkV6)
            {
                return "not an IP address";
            }

            // NAT64 lets IPv6-only networks reach IPv4 hosts; judge the IPv4 address inside
            if (Nat64.Contains(address))
            {
                return RefusalReason(new IPAddress(address.GetAddressBytes().Skip(12).ToArray()));
            }

            if (IPAddress.IPv6Loopback.Equals(address))
            {
                return "loopback";
            }

            if (address.IsIPv6LinkLocal)
            {
                return "link-local";
            }

            if (!GlobalUnicastV6.Contains(address))
            {
                // fc00::/7 (private), fe80::/10, ff00::/8 (multicast), ::/128 and the rest
                return address.IsIPv6Multicast ? "multicast" : "private network or reserved";
            }

            return BlockedV6.FirstOrDefault(b => b.Range.Contains(address)).Reason;
        }
    }

    // A CIDR range such as 10.0.0.0/8 (System.Net.IPNetwork arrives in .NET 8)
    public class AddressRange
    {
        private readonly byte[] _network;
        private readonly int _prefix;

        public AddressRange(string cidr)
        {
            var parts = cidr.Split('/');
            var address = IPAddress.Parse(parts[0]);

            _network = address.GetAddressBytes();
            _prefix = int.Parse(parts[1]);
            Family = address.AddressFamily;
        }

        public AddressFamily Family { get; }

        public bool Contains(IPAddress address)
        {
            if (address.AddressFamily != Family)
            {
                return false;
            }

            var bytes = address.GetAddressBytes();

            for (var bit = 0; bit < _prefix; bit++)
            {
                var mask = 0x80 >> (bit % 8);

                if ((bytes[bit / 8] & mask) != (_network[bit / 8] & mask))
                {
                    return false;
                }
            }

            return true;
        }
    }
}
