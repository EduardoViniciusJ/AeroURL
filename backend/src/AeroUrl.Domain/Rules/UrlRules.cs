using System.Net;
using System.Net.Sockets;

namespace AeroUrl.Domain.Rules
{
    public static class UrlRules
    {
        public const int MaxLength = 4_096;

        public static bool IsValid(string url)
        {
            return Validate(url) == UrlError.None;
        }

        // Returns the first rule the URL breaks, or UrlError.None when it is valid.
        public static UrlError Validate(string url)
        {
            if (string.IsNullOrWhiteSpace(url))
            {
                return UrlError.Empty;
            }

            if (url.Length > MaxLength)
            {
                return UrlError.TooLong;
            }

            if (!Uri.TryCreate(url, UriKind.Absolute, out Uri? uri))
            {
                return UrlError.NotAbsolute;
            }

            if (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
            {
                return UrlError.UnsupportedScheme;
            }

            // "https://google.com@evil.com" looks like Google but goes to evil.com.
            if (!string.IsNullOrEmpty(uri.UserInfo))
            {
                return UrlError.HasCredentials;
            }

            if (IsLocalHost(uri))
            {
                return UrlError.LocalAddress;
            }

            return UrlError.None;
        }

        // Only checks what is written in the URL. No DNS lookup: slow and easy to fool.
        private static bool IsLocalHost(Uri uri)
        {
            string host = uri.DnsSafeHost.TrimEnd('.');

            if (host.Equals("localhost", StringComparison.OrdinalIgnoreCase)
                || host.EndsWith(".localhost", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            if (!IPAddress.TryParse(host, out IPAddress? address))
            {
                return false;
            }

            return IsPrivateAddress(address);
        }

        private static bool IsPrivateAddress(IPAddress address)
        {
            if (address.IsIPv4MappedToIPv6)
            {
                address = address.MapToIPv4();
            }

            if (IPAddress.IsLoopback(address))
            {
                return true;
            }

            if (address.AddressFamily == AddressFamily.InterNetworkV6)
            {
                return address.Equals(IPAddress.IPv6Any)
                    || address.IsIPv6LinkLocal
                    || address.IsIPv6SiteLocal
                    || address.IsIPv6UniqueLocal;
            }

            byte[] bytes = address.GetAddressBytes();

            return bytes[0] == 0                                        // 0.0.0.0/8
                || bytes[0] == 10                                       // 10.0.0.0/8
                || (bytes[0] == 172 && bytes[1] >= 16 && bytes[1] <= 31) // 172.16.0.0/12
                || (bytes[0] == 192 && bytes[1] == 168)                 // 192.168.0.0/16
                || (bytes[0] == 169 && bytes[1] == 254);                // 169.254.0.0/16 (link-local)
        }
    }
}