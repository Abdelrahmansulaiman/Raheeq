using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Raheeq.Infrastructure;

public static class EncryptedSyncFile
{
    private static readonly byte[] Magic = "RAHEEQ01"u8.ToArray();
    public static byte[] Encrypt<T>(T value, string password)
    {
        var salt = RandomNumberGenerator.GetBytes(16); var nonce = RandomNumberGenerator.GetBytes(12);
        var key = Rfc2898DeriveBytes.Pbkdf2(password, salt, 210_000, HashAlgorithmName.SHA256, 32);
        var plain = JsonSerializer.SerializeToUtf8Bytes(value); var cipher = new byte[plain.Length]; var tag = new byte[16];
        using var aes = new AesGcm(key, 16); aes.Encrypt(nonce, plain, cipher, tag);
        return [.. Magic, .. salt, .. nonce, .. tag, .. cipher];
    }

    public static T Decrypt<T>(byte[] data, string password)
    {
        if (data.Length < 52 || !data.AsSpan(0, 8).SequenceEqual(Magic)) throw new InvalidDataException("Invalid Raheeq sync file.");
        var salt = data.AsSpan(8, 16); var nonce = data.AsSpan(24, 12); var tag = data.AsSpan(36, 16); var cipher = data.AsSpan(52);
        var key = Rfc2898DeriveBytes.Pbkdf2(password, salt, 210_000, HashAlgorithmName.SHA256, 32); var plain = new byte[cipher.Length];
        using var aes = new AesGcm(key, 16); aes.Decrypt(nonce, cipher, tag, plain);
        return JsonSerializer.Deserialize<T>(plain) ?? throw new InvalidDataException("Empty sync payload.");
    }
}
