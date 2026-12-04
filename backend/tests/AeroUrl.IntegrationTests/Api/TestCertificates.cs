using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace AeroUrl.IntegrationTests.Api
{
    // A throwaway certificate for the tests, created in memory. The real one stays in user-secrets.
    public static class TestCertificates
    {
        public const string Password = "test-certificate-password";

        private static readonly Lazy<string> DataProtectionPfx = new Lazy<string>(Create);

        public static string DataProtectionPfxBase64
        {
            get { return DataProtectionPfx.Value; }
        }

        public static string Create()
        {
            using (RSA rsa = RSA.Create(2048))
            {
                CertificateRequest request = new CertificateRequest(
                    "CN=AeroUrl Test Data Protection",
                    rsa,
                    HashAlgorithmName.SHA256,
                    RSASignaturePadding.Pkcs1);

                using (X509Certificate2 certificate = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddYears(1)))
                {
                    return Convert.ToBase64String(certificate.Export(X509ContentType.Pfx, Password));
                }
            }
        }
    }
}