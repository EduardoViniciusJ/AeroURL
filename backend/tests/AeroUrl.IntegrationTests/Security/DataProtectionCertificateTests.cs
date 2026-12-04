using System.Security.Cryptography.X509Certificates;

using AeroUrl.Infrastructure.Security;
using AeroUrl.IntegrationTests.Api;

using Microsoft.Extensions.Configuration;

namespace AeroUrl.IntegrationTests.Security
{
    public class DataProtectionCertificateTests
    {
        [Fact]
        public void Load_ValidPfx_ReturnsCertificateWithPrivateKey()
        {
            using (X509Certificate2 certificate = DataProtectionCertificate.Load(Configuration(TestCertificates.DataProtectionPfxBase64, TestCertificates.Password)))
            {
                Assert.True(certificate.HasPrivateKey);
            }
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("not base64!")]
        public void Load_MissingOrBrokenValue_FailsAtStartup(string? value)
        {
            Assert.Throws<InvalidOperationException>(() => DataProtectionCertificate.Load(Configuration(value, TestCertificates.Password)));
        }

        [Fact]
        public void Load_WrongPassword_FailsWithoutShowingThePassword()
        {
            InvalidOperationException error = Assert.Throws<InvalidOperationException>(
                () => DataProtectionCertificate.Load(Configuration(TestCertificates.DataProtectionPfxBase64, "wrong-password")));

            Assert.DoesNotContain("wrong-password", error.Message);
        }

        [Fact]
        public void Load_CertificateWithoutPrivateKey_Fails()
        {
            using (X509Certificate2 full = DataProtectionCertificate.Load(Configuration(TestCertificates.DataProtectionPfxBase64, TestCertificates.Password)))
            {
                string publicOnly = Convert.ToBase64String(full.Export(X509ContentType.Cert));

                Assert.Throws<InvalidOperationException>(() => DataProtectionCertificate.Load(Configuration(publicOnly, null)));
            }
        }

        private static IConfiguration Configuration(string? certificate, string? password)
        {
            return new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    [DataProtectionCertificate.CertificateKey] = certificate,
                    [DataProtectionCertificate.PasswordKey] = password
                })
                .Build();
        }
    }
}