using System;
using System.IO;
using System.Net;
using System.Net.Security;
using System.Reflection;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.RegularExpressions;

namespace Aerocode
{
    /// <summary>
    /// TLS setup for Windows 7: force TLS 1.2 and fall back to the bundled
    /// Mozilla CA bundle when the system root store is outdated.
    /// </summary>
    public static class TlsSupport
    {
        private static X509Certificate2Collection _bundledRoots;
        private static readonly System.Collections.Generic.HashSet<string> BundledThumbprints =
            new System.Collections.Generic.HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public static void Configure()
        {
            try
            {
                ServicePointManager.SecurityProtocol =
                    SecurityProtocolType.Tls12 | SecurityProtocolType.Tls11 | SecurityProtocolType.Tls;
                ServicePointManager.ServerCertificateValidationCallback = ValidateCertificate;
                LoadBundledRoots();
            }
            catch
            {
                // Keep default TLS behavior if anything here is unavailable.
            }
        }

        private static void LoadBundledRoots()
        {
            var roots = new X509Certificate2Collection();
            try
            {
                var assembly = Assembly.GetExecutingAssembly();
                using (var stream = assembly.GetManifestResourceStream("Aerocode.cacert.pem"))
                {
                    if (stream == null) return;
                    using (var reader = new StreamReader(stream, Encoding.ASCII))
                    {
                        var pem = reader.ReadToEnd();
                        var matches = Regex.Matches(
                            pem,
                            "-----BEGIN CERTIFICATE-----(.*?)-----END CERTIFICATE-----",
                            RegexOptions.Singleline);
                        foreach (Match match in matches)
                        {
                            var base64 = Regex.Replace(match.Groups[1].Value, @"\s+", "");
                            if (base64.Length == 0) continue;
                            try
                            {
                                var raw = Convert.FromBase64String(base64);
                                var cert = new X509Certificate2(raw);
                                roots.Add(cert);
                                BundledThumbprints.Add(cert.Thumbprint);
                            }
                            catch
                            {
                                // Skip a malformed certificate block.
                            }
                        }
                    }
                }
            }
            catch
            {
                // Leave the bundled store empty; system validation still works.
            }
            _bundledRoots = roots;
        }

        private static bool ValidateCertificate(
            object sender,
            X509Certificate certificate,
            X509Chain chain,
            SslPolicyErrors sslPolicyErrors)
        {
            if (sslPolicyErrors == SslPolicyErrors.None) return true;
            if ((sslPolicyErrors & SslPolicyErrors.RemoteCertificateNameMismatch) != 0) return false;
            if (certificate == null) return false;
            if (_bundledRoots == null || _bundledRoots.Count == 0) return false;

            try
            {
                var leaf = certificate as X509Certificate2 ?? new X509Certificate2(certificate);
                using (var customChain = new X509Chain())
                {
                    // Let the chain build even when the system does not know the root,
                    // then require the anchor to be one of the bundled Mozilla roots.
                    customChain.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
                    customChain.ChainPolicy.VerificationFlags = X509VerificationFlags.AllowUnknownCertificateAuthority;
                    customChain.ChainPolicy.ApplicationPolicy.Add(new Oid("1.3.6.1.5.5.7.3.1"));
                    customChain.ChainPolicy.ExtraStore.AddRange(_bundledRoots);
                    if (!customChain.Build(leaf)) return false;
                    if (customChain.ChainElements.Count == 0) return false;
                    var anchor = customChain.ChainElements[customChain.ChainElements.Count - 1].Certificate;
                    return anchor != null && BundledThumbprints.Contains(anchor.Thumbprint);
                }
            }
            catch
            {
                return false;
            }
        }
    }
}
