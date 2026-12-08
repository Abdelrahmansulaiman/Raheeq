using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.IO;

namespace Raheeq.Desktop;

public static class CertificateProvisioner
{
    public static IPAddress GetLanAddress() => NetworkInterface.GetAllNetworkInterfaces()
        .Where(x => x.OperationalStatus == OperationalStatus.Up && x.NetworkInterfaceType is not NetworkInterfaceType.Loopback and not NetworkInterfaceType.Tunnel)
        .SelectMany(x => x.GetIPProperties().UnicastAddresses)
        .Where(x => x.Address.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(x.Address))
        .OrderByDescending(x => x.Address.ToString().StartsWith("192.168.") || x.Address.ToString().StartsWith("10."))
        .Select(x => x.Address).FirstOrDefault() ?? IPAddress.Loopback;

    public static CertificateInfo EnsureCertificate(IPAddress ip)
    {
        var certDir = Path.Combine(Raheeq.Infrastructure.DatabaseBootstrap.DataRoot, "Certificates"); Directory.CreateDirectory(certDir);
        var rootPath = Path.Combine(certDir, "Raheeq-Root-CA.cer");
        using var my = new X509Store(StoreName.My, StoreLocation.CurrentUser); my.Open(OpenFlags.ReadWrite);
        var root = my.Certificates.OfType<X509Certificate2>().FirstOrDefault(x => x.Subject == "CN=Raheeq Local Root CA" && x.HasPrivateKey && x.NotAfter > DateTime.UtcNow.AddDays(60));
        if (root is null)
        {
            using var rootKey = RSA.Create(3072);
            var rootRequest = new CertificateRequest("CN=Raheeq Local Root CA", rootKey, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            rootRequest.CertificateExtensions.Add(new X509BasicConstraintsExtension(true, false, 0, true));
            rootRequest.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.KeyCertSign | X509KeyUsageFlags.CrlSign, true));
            rootRequest.CertificateExtensions.Add(new X509SubjectKeyIdentifierExtension(rootRequest.PublicKey, false));
            using var createdRoot = rootRequest.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(730));
            root = X509CertificateLoader.LoadPkcs12(createdRoot.Export(X509ContentType.Pkcs12), null, X509KeyStorageFlags.UserKeySet | X509KeyStorageFlags.PersistKeySet);
            my.Add(root);
            using var trusted = new X509Store(StoreName.Root, StoreLocation.CurrentUser); trusted.Open(OpenFlags.ReadWrite); trusted.Add(X509CertificateLoader.LoadCertificate(root.Export(X509ContentType.Cert)));
        }
        var existingServer = my.Certificates.OfType<X509Certificate2>().FirstOrDefault(x => x.FriendlyName == $"Raheeq Sync {ip}" && x.HasPrivateKey && x.NotAfter > DateTime.UtcNow.AddDays(30));
        if (existingServer is not null)
        {
            File.WriteAllBytes(rootPath, root.Export(X509ContentType.Cert));
            return new(existingServer, rootPath, root.Thumbprint, ip);
        }
        using var serverKey = RSA.Create(2048);
        var request = new CertificateRequest($"CN={Environment.MachineName}", serverKey, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        var san = new SubjectAlternativeNameBuilder(); san.AddIpAddress(ip); san.AddIpAddress(IPAddress.Loopback); san.AddDnsName(Environment.MachineName); san.AddDnsName("localhost");
        request.CertificateExtensions.Add(san.Build());
        request.CertificateExtensions.Add(new X509BasicConstraintsExtension(false, false, 0, true));
        request.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature | X509KeyUsageFlags.KeyEncipherment, true));
        request.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension([new Oid("1.3.6.1.5.5.7.3.1")], true));
        var serial = RandomNumberGenerator.GetBytes(16);
        using var issued = request.Create(root, DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(397), serial);
        using var createdServer = issued.CopyWithPrivateKey(serverKey);
        var server = X509CertificateLoader.LoadPkcs12(createdServer.Export(X509ContentType.Pkcs12), null, X509KeyStorageFlags.UserKeySet | X509KeyStorageFlags.PersistKeySet);
        server.FriendlyName = $"Raheeq Sync {ip}"; my.Add(server);
        File.WriteAllBytes(rootPath, root.Export(X509ContentType.Cert));
        return new(server, rootPath, root.Thumbprint, ip);
    }
}

public sealed record CertificateInfo(X509Certificate2 ServerCertificate, string RootCertificatePath, string RootThumbprint, IPAddress Address);
