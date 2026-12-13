using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using MovieInfoBackend.Helpers;

namespace TestMovieInfoBackend.Helpers;

public class DataProtectionCertificateHelperTests
{
    private const string Password = "test-password";

    private static X509Certificate2 CreateCertificate()
    {
        using RSA key = RSA.Create(2048);
        CertificateRequest request = new("CN=Test data protection", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        return request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void LoadCertificate_NothingConfigured_ReturnsNull(string? pfxBase64)
    {
        Assert.Null(DataProtectionCertificateHelper.LoadCertificate(pfxBase64, Password));
    }

    [Fact]
    public void LoadCertificate_PfxWithItsPassword_ReturnsTheCertificateWithItsPrivateKey()
    {
        using X509Certificate2 certificate = CreateCertificate();
        string pfxBase64 = Convert.ToBase64String(certificate.Export(X509ContentType.Pfx, Password));

        using X509Certificate2? loaded = DataProtectionCertificateHelper.LoadCertificate(pfxBase64, Password);

        Assert.NotNull(loaded);
        Assert.Equal(certificate.Thumbprint, loaded.Thumbprint);
        Assert.True(loaded.HasPrivateKey);
    }

    [Fact]
    public void LoadCertificate_WrongPassword_Throws()
    {
        using X509Certificate2 certificate = CreateCertificate();
        string pfxBase64 = Convert.ToBase64String(certificate.Export(X509ContentType.Pfx, Password));

        Assert.ThrowsAny<CryptographicException>(() => DataProtectionCertificateHelper.LoadCertificate(pfxBase64, "another password"));
    }

    [Fact]
    public void LoadCertificate_CertificateWithoutPrivateKey_Throws()
    {
        using X509Certificate2 certificate = CreateCertificate();
        using X509Certificate2 publicOnly = X509CertificateLoader.LoadCertificate(certificate.Export(X509ContentType.Cert));
        string pfxBase64 = Convert.ToBase64String(publicOnly.Export(X509ContentType.Pfx, Password));

        Assert.Throws<InvalidOperationException>(() => DataProtectionCertificateHelper.LoadCertificate(pfxBase64, Password));
    }

    [Fact]
    public void LoadCertificate_NotACertificate_Throws()
    {
        Assert.ThrowsAny<Exception>(() => DataProtectionCertificateHelper.LoadCertificate("not base64 at all!", Password));
        Assert.ThrowsAny<CryptographicException>(() => DataProtectionCertificateHelper.LoadCertificate(Convert.ToBase64String([1, 2, 3]), Password));
    }
}
