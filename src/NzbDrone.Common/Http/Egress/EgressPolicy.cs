using System;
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

    // Private ranges the user allows links from metadata to reach, such as a repository they host
    public interface IEgressAllowList
    {
        IReadOnlyList<AddressRange> AllowedRanges { get; }
    }

    // Links found in metadata may only reach public internet addresses (#63, docs/egress.md).
    // Everything else is refused: private networks, the Scholarr host itself, link-local and
    // cloud-metadata addresses, and the special-purpose ranges, including IPv4 addresses
    // written inside IPv6 ones. Parts of the private ranges can be allowed in Settings; loopback,
    // link-local, cloud metadata and the rest never can.
    public class EgressPolicy : IEgressPolicy
    {
        // What the allowed private ranges setting may contain
        public static readonly IReadOnlyList<AddressRange> AllowablePrivateRanges = new[]
        {
            new AddressRange("10.0.0.0/8"),
            new AddressRange("100.64.0.0/10"),
            new AddressRange("172.16.0.0/12"),
            new AddressRange("192.168.0.0/16"),
            new AddressRange("fc00::/7")
        };

        // Cloud metadata services inside the allowable ranges (AWS over IPv6, Alibaba Cloud): never allowed
        private static readonly IReadOnlyList<IPAddress> CloudMetadata = new[]
        {
            IPAddress.Parse("fd00:ec2::254"),
            IPAddress.Parse("100.100.100.200")
        };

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

        private readonly IEgressAllowList _allowList;

        public EgressPolicy(IEgressAllowList allowList)
        {
            _allowList = allowList;
        }

        public string RefusalReason(IPAddress address)
        {
            if (address.IsIPv4MappedToIPv6)
            {
                address = address.MapToIPv4();
            }

            if (CloudMetadata.Contains(address))
            {
                return "cloud metadata";
            }

            var reason = BuiltInRefusalReason(address);

            if (reason != null &&
                AllowablePrivateRanges.Any(r => r.Contains(address)) &&
                (_allowList?.AllowedRanges ?? Array.Empty<AddressRange>()).Any(r => r.Contains(address)))
            {
                return null;
            }

            return reason;
        }

        // Null when the comma-separated ranges are all allowable, otherwise what is wrong
        public static string ValidateAllowedRanges(string ranges)
        {
            foreach (var text in SplitRanges(ranges))
            {
                if (!AddressRange.TryParse(text, out var range))
                {
                    return $"'{text}' is not a range like 10.154.0.0/16";
                }

                if (!AllowablePrivateRanges.Any(range.IsWithin) || CloudMetadata.Any(range.Contains))
                {
                    return $"'{text}' is not inside a private range (10/8, 100.64/10, 172.16/12, 192.168/16, fc00::/7); loopback, link-local and cloud-metadata addresses can never be allowed";
                }
            }

            return null;
        }

        public static List<AddressRange> ParseAllowedRanges(string ranges)
        {
            return SplitRanges(ranges)
                .Select(text => AddressRange.TryParse(text, out var range) ? range : null)
                .Where(range => range != null && AllowablePrivateRanges.Any(range.IsWithin) && !CloudMetadata.Any(range.Contains))
                .ToList();
        }

        private static IEnumerable<string> SplitRanges(string ranges)
        {
            return (ranges ?? string.Empty).Split(new[] { ',', ' ', '\n' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        }

        private string BuiltInRefusalReason(IPAddress address)
        {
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
            if (!TryParts(cidr, out var address, out var prefix))
            {
                throw new FormatException($"Not an address range: {cidr}");
            }

            _network = address.GetAddressBytes();
            _prefix = prefix;
            Family = address.AddressFamily;
        }

        public AddressFamily Family { get; }

        public static bool TryParse(string cidr, out AddressRange range)
        {
            range = TryParts(cidr, out _, out _) ? new AddressRange(cidr) : null;

            return range != null;
        }

        // Whether every address in this range is also in the other one
        public bool IsWithin(AddressRange other)
        {
            return Family == other.Family && _prefix >= other._prefix && other.Contains(new IPAddress(_network));
        }

        public override string ToString()
        {
            return $"{new IPAddress(_network)}/{_prefix}";
        }

        private static bool TryParts(string cidr, out IPAddress address, out int prefix)
        {
            address = null;
            prefix = 0;
            var parts = (cidr ?? string.Empty).Split('/');

            return parts.Length == 2 &&
                   IPAddress.TryParse(parts[0], out address) &&
                   int.TryParse(parts[1], out prefix) &&
                   prefix >= 0 &&
                   prefix <= (address.AddressFamily == AddressFamily.InterNetwork ? 32 : 128);
        }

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
