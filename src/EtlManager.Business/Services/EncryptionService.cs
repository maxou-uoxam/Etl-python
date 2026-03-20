using EtlManager.Core.Interfaces;
using System.Security.Cryptography;
using System.Text;

namespace EtlManager.Business.Services;

/// <summary>
/// AES-256 encryption for storing SQL Server credentials securely.
/// Key is derived from the machine's unique identifier.
/// </summary>
public class EncryptionService : IEncryptionService
{
    private readonly byte[] _key;
    private const int KeySize = 32;
    private const int IvSize = 16;

    public EncryptionService()
    {
        // Derive key from machine-specific data so encrypted values are machine-bound
        var machineId = Environment.MachineName + Environment.UserName;
        using var sha = SHA256.Create();
        _key = sha.ComputeHash(Encoding.UTF8.GetBytes(machineId + "EtlManager_v1"));
    }

    public string Encrypt(string plainText)
    {
        if (string.IsNullOrEmpty(plainText)) return string.Empty;

        using var aes = Aes.Create();
        aes.Key = _key;
        aes.GenerateIV();

        using var encryptor = aes.CreateEncryptor();
        var plainBytes = Encoding.UTF8.GetBytes(plainText);
        var encryptedBytes = encryptor.TransformFinalBlock(plainBytes, 0, plainBytes.Length);

        // Prepend IV to the encrypted data
        var result = new byte[IvSize + encryptedBytes.Length];
        Array.Copy(aes.IV, 0, result, 0, IvSize);
        Array.Copy(encryptedBytes, 0, result, IvSize, encryptedBytes.Length);

        return Convert.ToBase64String(result);
    }

    public string Decrypt(string cipherText)
    {
        if (string.IsNullOrEmpty(cipherText)) return string.Empty;

        try
        {
            var cipherBytes = Convert.FromBase64String(cipherText);
            using var aes = Aes.Create();
            aes.Key = _key;

            var iv = new byte[IvSize];
            Array.Copy(cipherBytes, 0, iv, 0, IvSize);
            aes.IV = iv;

            var encrypted = new byte[cipherBytes.Length - IvSize];
            Array.Copy(cipherBytes, IvSize, encrypted, 0, encrypted.Length);

            using var decryptor = aes.CreateDecryptor();
            var plainBytes = decryptor.TransformFinalBlock(encrypted, 0, encrypted.Length);
            return Encoding.UTF8.GetString(plainBytes);
        }
        catch
        {
            return string.Empty;
        }
    }
}
