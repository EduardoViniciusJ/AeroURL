using System.Net;
using System.Net.Sockets;

namespace AeroUrl.Api.Security
{
    // Turns the client IP into the key used by the rate limit.
    public static class ClientIpKey
    {
        public const string Unknown = "unknown";

        // IPv6 users usually get a whole /64 block, so the limit counts the block, not one address.
        private const int IPv6PrefixBytes = 8;

        public static string FromAddress(IPAddress? address)
        {
            if (address is null)
            {
                return Unknown;
            }

            // "::ffff:203.0.113.5" is an IPv4 address written as IPv6.
            if (address.IsIPv4MappedToIPv6)
            {
                address = address.MapToIPv4();
            }

            if (address.AddressFamily != AddressFamily.InterNetworkV6)
            {
                return address.ToString();
            }

            byte[] bytes = address.GetAddressBytes();
            Array.Clear(bytes, IPv6PrefixBytes, bytes.Length - IPv6PrefixBytes);

            return new IPAddress(bytes) + "/64";
        }
    }
}