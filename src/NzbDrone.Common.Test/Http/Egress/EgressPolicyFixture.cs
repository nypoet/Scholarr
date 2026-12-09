using System.Net;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Common.Http.Egress;

namespace NzbDrone.Common.Test.Http.Egress
{
    // #63: links from metadata may reach only public internet addresses
    [TestFixture]
    public class EgressPolicyFixture
    {
        private readonly EgressPolicy _policy = new ();

        [TestCase("0.0.0.0", "unspecified")]
        [TestCase("10.0.0.1", "private network")]
        [TestCase("10.154.30.18", "private network")]
        [TestCase("100.100.100.200", "carrier-grade NAT")]
        [TestCase("127.0.0.1", "loopback")]
        [TestCase("127.255.255.254", "loopback")]
        [TestCase("169.254.169.254", "link-local or cloud metadata")]
        [TestCase("172.16.0.1", "private network")]
        [TestCase("172.31.255.255", "private network")]
        [TestCase("192.0.2.1", "documentation")]
        [TestCase("192.168.1.1", "private network")]
        [TestCase("198.18.0.1", "benchmarking")]
        [TestCase("224.0.0.1", "multicast")]
        [TestCase("255.255.255.255", "reserved or broadcast")]
        [TestCase("::", "private network or reserved")]
        [TestCase("::1", "loopback")]
        [TestCase("::ffff:10.0.0.1", "private network")]
        [TestCase("::ffff:127.0.0.1", "loopback")]
        [TestCase("::ffff:169.254.169.254", "link-local or cloud metadata")]
        [TestCase("64:ff9b::a00:1", "private network")]
        [TestCase("fe80::1", "link-local")]
        [TestCase("fc00::1", "private network or reserved")]
        [TestCase("fd00:ec2::254", "private network or reserved")]
        [TestCase("ff02::1", "multicast")]
        [TestCase("2001:db8::1", "documentation")]
        [TestCase("2001::1", "special-purpose")]
        [TestCase("2002:a00:1::1", "6to4")]
        public void should_refuse_non_public_address(string address, string reason)
        {
            _policy.RefusalReason(IPAddress.Parse(address)).Should().Be(reason);
        }

        [TestCase("8.8.8.8")]
        [TestCase("11.0.0.1")]
        [TestCase("172.32.0.1")]
        [TestCase("192.169.0.1")]
        [TestCase("104.18.0.1")]
        [TestCase("2606:4700::1111")]
        [TestCase("::ffff:8.8.8.8")]
        [TestCase("64:ff9b::808:808")]
        public void should_allow_public_address(string address)
        {
            _policy.RefusalReason(IPAddress.Parse(address)).Should().BeNull();
        }
    }
}
