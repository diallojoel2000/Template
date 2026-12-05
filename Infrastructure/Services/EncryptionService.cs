using Application.Common.Exceptions;
using Application.Common.Interfaces;
using Application.Common.Models;
using System.Security.Cryptography;
using System.Text;

namespace Infrastructure.Services;

public class EncryptionService : IEncryptionService
{
    //No Constructor please
    public string DecryptAes(string cipherText)
    {
        var secretkey = Encoding.UTF8.GetBytes(EncryptionDetails.ClientKey);
        var ivKey = Encoding.UTF8.GetBytes(EncryptionDetails.ClientSalt);

        byte[] encrypted;
        try
        {
            encrypted = Convert.FromBase64String(cipherText);
        }
        catch (FormatException)
        {
            throw new ArgumentException("Invalid cipher text.", nameof(cipherText));
        }
        return DecryptStringFromBytes(encrypted, secretkey, ivKey);
    }
    public string EncryptAes(string plainText)
    {
        var secretkey = Encoding.UTF8.GetBytes(EncryptionDetails.ClientKey);
        var ivKey = Encoding.UTF8.GetBytes(EncryptionDetails.ClientSalt);

        return EncryptStringToBytes(plainText, secretkey, ivKey);
    }
    public string UrlSafeEncryptAes(string plainText)
    {
        var encrypted = EncryptAes(plainText);
        // Make the encrypted string URL-safe
        var urlSafeEncrypted = encrypted.Replace('+', '-').Replace('/', '_').TrimEnd('=');
        return urlSafeEncrypted;
    }
    public string UrlSafeDecryptAes(string urlSafeCipherText)
    {
        ArgumentException.ThrowIfNullOrEmpty(urlSafeCipherText);
        // Revert the URL-safe changes
        var paddedLength = urlSafeCipherText.Length % 4;
        if (paddedLength > 0)
        {
            urlSafeCipherText += new string('=', 4 - paddedLength); // Pad with '=' to make length a multiple of 4
        }
        var cipherText = urlSafeCipherText.Replace('-', '+').Replace('_', '/');
        return DecryptAes(cipherText);
    }
    public bool IsValidId(string modelId)
    {
        try
        {
            return long.TryParse(UrlSafeDecryptAes(modelId), out var id) && id != 0;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }
    public long GetDecryptedId(string modelId)
    {
        try
        {
            if (long.TryParse(UrlSafeDecryptAes(modelId), out var id) && id != 0)
            {
                return id;
            }
        }
        catch (ArgumentException)
        {
        }
        throw new NotFoundException("Id", modelId);
    }
    private static string DecryptStringFromBytes(byte[] cipherText, byte[] key, byte[] iv)
    {
        if (cipherText == null || cipherText.Length <= 0)
        {
            throw new ArgumentNullException(nameof(cipherText));
        }

        using var aesAlg = Aes.Create();
        aesAlg.Key = key;
        try
        {
            return Encoding.UTF8.GetString(aesAlg.DecryptCbc(cipherText, iv, PaddingMode.PKCS7));
        }
        catch (CryptographicException)
        {
            throw new ArgumentException("Invalid cipher text.", nameof(cipherText));
        }
    }
    private static string EncryptStringToBytes(string plainText, byte[] key, byte[] iv)
    {
        if (string.IsNullOrEmpty(plainText))
        {
            throw new ArgumentNullException(nameof(plainText));
        }

        using var aesAlg = Aes.Create();
        aesAlg.Key = key;
        var encrypted = aesAlg.EncryptCbc(Encoding.UTF8.GetBytes(plainText), iv, PaddingMode.PKCS7);
        return Convert.ToBase64String(encrypted);
    }
}
