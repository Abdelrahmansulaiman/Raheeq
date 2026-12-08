using System.Security.Cryptography;
using System.Text.Json;
using System.IO;

namespace Raheeq.Desktop;

public sealed class PairingService
{
    private readonly object gate = new();
    private readonly string path;
    private Dictionary<string, PairedDevice> devices;
    private readonly Dictionary<string, DateTimeOffset> replay = new(StringComparer.Ordinal);
    private string? pairingTokenHash;
    private DateTimeOffset pairingExpires;

    public PairingService(string? storagePath = null)
    {
        path = storagePath ?? Path.Combine(Raheeq.Infrastructure.DatabaseBootstrap.DataRoot, "Sync", "devices.json");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        devices = File.Exists(path) ? JsonSerializer.Deserialize<Dictionary<string, PairedDevice>>(File.ReadAllText(path)) ?? [] : [];
    }

    public PairingOffer CreateOffer(Uri address)
    {
        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(24));
        lock (gate) { pairingTokenHash = Hash(token); pairingExpires = DateTimeOffset.UtcNow.AddMinutes(5); }
        return new(address.ToString().TrimEnd('/'), token, pairingExpires);
    }

    public string? Pair(string deviceId, string deviceName, string token)
    {
        lock (gate)
        {
            if (pairingTokenHash is null || DateTimeOffset.UtcNow > pairingExpires || !FixedEquals(pairingTokenHash, Hash(token))) return null;
            pairingTokenHash = null;
            var accessToken = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
            devices[deviceId] = new(deviceId, string.IsNullOrWhiteSpace(deviceName) ? "iPhone" : deviceName.Trim(), Hash(accessToken), DateTimeOffset.UtcNow, false);
            Save();
            return accessToken;
        }
    }

    public bool Authenticate(string deviceId, string? bearer, string requestId)
    {
        if (string.IsNullOrWhiteSpace(bearer) || string.IsNullOrWhiteSpace(requestId)) return false;
        lock (gate)
        {
            CleanupReplay();
            if (replay.ContainsKey(requestId) || !devices.TryGetValue(deviceId, out var device) || device.Revoked || !FixedEquals(device.TokenHash, Hash(bearer))) return false;
            replay[requestId] = DateTimeOffset.UtcNow;
            return true;
        }
    }

    public IReadOnlyList<PairedDevice> Devices { get { lock (gate) return devices.Values.ToList(); } }
    public void Revoke(string deviceId) { lock (gate) { if (devices.TryGetValue(deviceId, out var d)) { devices[deviceId] = d with { Revoked = true }; Save(); } } }
    private void CleanupReplay() { foreach (var key in replay.Where(x => x.Value < DateTimeOffset.UtcNow.AddMinutes(-10)).Select(x => x.Key).ToList()) replay.Remove(key); }
    private void Save() => File.WriteAllText(path, JsonSerializer.Serialize(devices, new JsonSerializerOptions { WriteIndented = true }));
    private static string Hash(string value) => Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(value)));
    private static bool FixedEquals(string a, string b) => CryptographicOperations.FixedTimeEquals(Convert.FromHexString(a), Convert.FromHexString(b));
}

public sealed record PairingOffer(string Address, string Token, DateTimeOffset ExpiresAt);
public sealed record PairedDevice(string DeviceId, string Name, string TokenHash, DateTimeOffset PairedAt, bool Revoked);
