using System.Net;

using AeroUrl.Api.Security;

namespace AeroUrl.UnitTests.Security
{
    public class ClientIpKeyTests
    {
        [Fact]
        public void FromAddress_IPv4_UsesExactAddress()
        {
            Assert.Equal("203.0.113.5", ClientIpKey.FromAddress(IPAddress.Parse("203.0.113.5")));
        }

        [Fact]
        public void FromAddress_IPv4MappedToIPv6_UsesIPv4()
        {
            Assert.Equal("203.0.113.5", ClientIpKey.FromAddress(IPAddress.Parse("::ffff:203.0.113.5")));
        }

        [Fact]
        public void FromAddress_IPv6SameBlock_ReturnsSameKey()
        {
            string first = ClientIpKey.FromAddress(IPAddress.Parse("2001:db8:aaaa:bbbb::1"));
            string second = ClientIpKey.FromAddress(IPAddress.Parse("2001:db8:aaaa:bbbb:ffff:1234:5678:9abc"));

            Assert.Equal("2001:db8:aaaa:bbbb::/64", first);
            Assert.Equal(first, second);
        }

        [Fact]
        public void FromAddress_IPv6DifferentBlock_ReturnsDifferentKey()
        {
            string first = ClientIpKey.FromAddress(IPAddress.Parse("2001:db8:aaaa:bbbb::1"));
            string second = ClientIpKey.FromAddress(IPAddress.Parse("2001:db8:aaaa:cccc::1"));

            Assert.NotEqual(first, second);
        }

        [Fact]
        public void FromAddress_Null_ReturnsUnknown()
        {
            Assert.Equal(ClientIpKey.Unknown, ClientIpKey.FromAddress(null));
        }
    }
}