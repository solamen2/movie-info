using System.Security.Cryptography.X509Certificates;

namespace MovieInfoBackend.Helpers;

public static class DataProtectionCertificateHelper
{
    // The certificate that the data protection keys (which the login cookies are encrypted with) are themselves
    // encrypted with before they are stored in the database: a PFX file, written out as base64 so that it fits in an
    // environment variable. Null when there is none. Throws when what is there is not a certificate with its private
    // key: starting without it would quietly store the keys unencrypted.
    public static X509Certificate2? LoadCertificate(string? pfxBase64, string? password)
    {
        if (string.IsNullOrWhiteSpace(pfxBase64))
        {
            return null;
        }

        X509Certificate2 certificate = X509CertificateLoader.LoadPkcs12(Convert.FromBase64String(pfxBase64), password);
        return !certificate.HasPrivateKey
            ? throw new InvalidOperationException("The data protection certificate has no private key, which decrypting the keys needs.")
            : certificate;
    }
}
