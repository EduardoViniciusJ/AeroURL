using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

using Microsoft.Extensions.Configuration;

namespace AeroUrl.Infrastructure.Security
{
    // Certificate that encrypts the session cookie keys before they go to PostgreSQL (T16).
    // It lives outside the database (user-secrets here, Dokploy variables in production):
    // whoever reads the database alone cannot forge a session cookie.
    public static class DataProtectionCertificate
    {
        public const string CertificateKey = "DataProtection:Certificate";

        public const string PasswordKey = "DataProtection:CertificatePassword";

        // Reads a base64 PFX (certificate + private key) from configuration.
        public static X509Certificate2 Load(IConfiguration configuration)
        {
            string? base64 = configuration[CertificateKey];
            string? password = configuration[PasswordKey];

            if (string.IsNullOrWhiteSpace(base64))
            {
                throw new InvalidOperationException(
                    $"{CertificateKey} is required (user-secrets): a base64 PFX that encrypts the session cookie keys.");
            }

            byte[] pfx;

            try
            {
                pfx = Convert.FromBase64String(base64.Trim());
            }
            catch (FormatException)
            {
                throw new InvalidOperationException($"{CertificateKey} is not valid base64.");
            }

            X509Certificate2 certificate;

            try
            {
                // EphemeralKeySet: the private key stays in memory, never written to the machine's key store.
                certificate = X509CertificateLoader.LoadPkcs12(pfx, password, X509KeyStorageFlags.EphemeralKeySet);
            }
            catch (CryptographicException)
            {
                // The message never includes the password or the certificate content.
                throw new InvalidOperationException($"{CertificateKey} could not be opened. Check the PFX and {PasswordKey}.");
            }

            if (!certificate.HasPrivateKey || certificate.GetRSAPrivateKey() is null)
            {
                certificate.Dispose();

                throw new InvalidOperationException($"{CertificateKey} must contain an RSA private key.");
            }

            return certificate;
        }
    }
}