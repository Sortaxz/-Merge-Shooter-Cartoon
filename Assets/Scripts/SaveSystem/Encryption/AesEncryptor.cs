using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace SaveSystem.Encryption
{
    /// <summary>
    /// AES-256-CBC + HMAC-SHA256 (Encrypt-then-MAC) ile rastgele IV kullanan şifreleyici (B15).
    /// Eski sürümlerde (V1) sabit IV ile şifrelenmiş kayıtları geriye dönük uyumlu olarak çözebilir.
    /// </summary>
    public class AesEncryptor : ISaveEncryptor
    {
        public static bool SuppressErrorLogs { get; set; }

        private const string Version2Prefix = "V2:";
        private const int IvLength = 16;
        private const int HmacLength = 32;

        private readonly byte[] _legacyKey;
        private readonly byte[] _legacyIv;
        private readonly byte[] _encKey;
        private readonly byte[] _macKey;

        public AesEncryptor(string keyString, string ivString)
        {
            if (string.IsNullOrEmpty(keyString))
                throw new ArgumentException("Encryption key cannot be null or empty.", nameof(keyString));

            _legacyKey = GetBytes(keyString, 32); // 256 bits for legacy AES-256
            _legacyIv = GetBytes(ivString ?? string.Empty, IvLength); // 128 bits for legacy V1

            // V2 için şifreleme ve bütünlük (HMAC) anahtarlarını ayrı domain'lerle türet
            _encKey = DeriveSubKey(keyString, "SaveSystem.AES256.ENC.V2");
            _macKey = DeriveSubKey(keyString, "SaveSystem.HMACSHA256.MAC.V2");
        }

        public string Encrypt(string data)
        {
            if (string.IsNullOrEmpty(data))
                return string.Empty;

            try
            {
                byte[] iv = new byte[IvLength];
                using (var rng = RandomNumberGenerator.Create())
                {
                    rng.GetBytes(iv);
                }

                byte[] cipherText;
                using (Aes aesAlg = Aes.Create())
                {
                    aesAlg.Mode = CipherMode.CBC;
                    aesAlg.Padding = PaddingMode.PKCS7;
                    aesAlg.Key = _encKey;
                    aesAlg.IV = iv;

                    using (ICryptoTransform encryptor = aesAlg.CreateEncryptor(aesAlg.Key, aesAlg.IV))
                    using (MemoryStream msEncrypt = new MemoryStream())
                    {
                        using (CryptoStream csEncrypt = new CryptoStream(msEncrypt, encryptor, CryptoStreamMode.Write))
                        using (StreamWriter swEncrypt = new StreamWriter(csEncrypt, Encoding.UTF8))
                        {
                            swEncrypt.Write(data);
                        }

                        cipherText = msEncrypt.ToArray();
                    }
                }

                byte[] ivAndCipher = new byte[IvLength + cipherText.Length];
                Buffer.BlockCopy(iv, 0, ivAndCipher, 0, IvLength);
                Buffer.BlockCopy(cipherText, 0, ivAndCipher, IvLength, cipherText.Length);

                byte[] mac;
                using (var hmac = new HMACSHA256(_macKey))
                {
                    mac = hmac.ComputeHash(ivAndCipher);
                }

                // Payload: [16-byte IV][32-byte HMAC-SHA256][Ciphertext]
                byte[] payload = new byte[IvLength + HmacLength + cipherText.Length];
                Buffer.BlockCopy(iv, 0, payload, 0, IvLength);
                Buffer.BlockCopy(mac, 0, payload, IvLength, HmacLength);
                Buffer.BlockCopy(cipherText, 0, payload, IvLength + HmacLength, cipherText.Length);

                return Version2Prefix + Convert.ToBase64String(payload);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SaveSystem] Şifreleme hatası (Encryption failed). Hata: {ex.Message}");
                return null;
            }
        }

        public string Decrypt(string encryptedData)
        {
            if (string.IsNullOrEmpty(encryptedData))
                return string.Empty;

            if (encryptedData.StartsWith(Version2Prefix, StringComparison.Ordinal))
            {
                return DecryptV2(encryptedData.Substring(Version2Prefix.Length));
            }

            return DecryptLegacyV1(encryptedData);
        }

        private static void LogError(string message)
        {
            if (!SuppressErrorLogs)
            {
                Debug.LogError(message);
            }
        }

        private string DecryptV2(string base64Payload)
        {
            try
            {
                byte[] payload = Convert.FromBase64String(base64Payload);
                if (payload.Length <= IvLength + HmacLength)
                {
                    LogError("[SaveSystem] Şifre çözme hatası (V2): Veri kesik veya geçersiz uzunlukta.");
                    return null;
                }

                int cipherLength = payload.Length - IvLength - HmacLength;
                byte[] iv = new byte[IvLength];
                byte[] storedMac = new byte[HmacLength];
                byte[] cipherText = new byte[cipherLength];

                Buffer.BlockCopy(payload, 0, iv, 0, IvLength);
                Buffer.BlockCopy(payload, IvLength, storedMac, 0, HmacLength);
                Buffer.BlockCopy(payload, IvLength + HmacLength, cipherText, 0, cipherLength);

                // Önce HMAC bütünlüğünü sabit zamanlı doğrula (Encrypt-then-MAC)
                byte[] ivAndCipher = new byte[IvLength + cipherLength];
                Buffer.BlockCopy(iv, 0, ivAndCipher, 0, IvLength);
                Buffer.BlockCopy(cipherText, 0, ivAndCipher, IvLength, cipherLength);

                byte[] computedMac;
                using (var hmac = new HMACSHA256(_macKey))
                {
                    computedMac = hmac.ComputeHash(ivAndCipher);
                }

                if (!FixedTimeEquals(storedMac, computedMac))
                {
                    LogError("[SaveSystem] Kayıt bütünlüğü doğrulaması (HMAC) başarısız! Dosya bozulmuş veya değiştirilmiş olabilir.");
                    return null;
                }

                using (Aes aesAlg = Aes.Create())
                {
                    aesAlg.Mode = CipherMode.CBC;
                    aesAlg.Padding = PaddingMode.PKCS7;
                    aesAlg.Key = _encKey;
                    aesAlg.IV = iv;

                    using (ICryptoTransform decryptor = aesAlg.CreateDecryptor(aesAlg.Key, aesAlg.IV))
                    using (MemoryStream msDecrypt = new MemoryStream(cipherText))
                    using (CryptoStream csDecrypt = new CryptoStream(msDecrypt, decryptor, CryptoStreamMode.Read))
                    using (StreamReader srDecrypt = new StreamReader(csDecrypt, Encoding.UTF8))
                    {
                        return srDecrypt.ReadToEnd();
                    }
                }
            }
            catch (Exception ex)
            {
                LogError($"[SaveSystem] Şifre çözme hatası (V2 Decryption failed). Veri bozuk veya Key yanlış olabilir. Hata: {ex.Message}");
                return null;
            }
        }

        private string DecryptLegacyV1(string encryptedData)
        {
            try
            {
                byte[] cipherText = Convert.FromBase64String(encryptedData);
                if (cipherText.Length == 0 || cipherText.Length % 16 != 0)
                {
                    LogError("[SaveSystem] Şifre çözme hatası (V1): Geçersiz şifreli blok uzunluğu.");
                    return null;
                }

                using (Aes aesAlg = Aes.Create())
                {
                    aesAlg.Key = _legacyKey;
                    aesAlg.IV = _legacyIv;

                    using (ICryptoTransform decryptor = aesAlg.CreateDecryptor(aesAlg.Key, aesAlg.IV))
                    using (MemoryStream msDecrypt = new MemoryStream(cipherText))
                    using (CryptoStream csDecrypt = new CryptoStream(msDecrypt, decryptor, CryptoStreamMode.Read))
                    using (StreamReader srDecrypt = new StreamReader(csDecrypt, Encoding.UTF8))
                    {
                        return srDecrypt.ReadToEnd();
                    }
                }
            }
            catch (Exception ex)
            {
                LogError($"[SaveSystem] Şifre çözme hatası (Decryption failed). Veri bozuk veya Key yanlış olabilir. Hata: {ex.Message}");
                return null;
            }
        }

        private static byte[] DeriveSubKey(string masterKey, string domain)
        {
            using (var sha256 = SHA256.Create())
            {
                byte[] input = Encoding.UTF8.GetBytes($"{domain}:{masterKey}");
                return sha256.ComputeHash(input);
            }
        }

        private static bool FixedTimeEquals(byte[] a, byte[] b)
        {
            if (a == null || b == null || a.Length != b.Length)
                return false;

            int diff = 0;
            for (int i = 0; i < a.Length; i++)
            {
                diff |= a[i] ^ b[i];
            }

            return diff == 0;
        }

        private static byte[] GetBytes(string str, int length)
        {
            byte[] bytes = new byte[length];
            byte[] stringBytes = Encoding.UTF8.GetBytes(str);
            Array.Copy(stringBytes, bytes, Math.Min(stringBytes.Length, length));
            return bytes;
        }
    }
}
