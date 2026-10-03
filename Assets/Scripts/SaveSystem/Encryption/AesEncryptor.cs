using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace SaveSystem.Encryption
{
    public class AesEncryptor : ISaveEncryptor
    {
        private readonly byte[] _key;
        private readonly byte[] _iv;

        public AesEncryptor(string keyString, string ivString)
        {
            _key = GetBytes(keyString, 32); // 256 bits for AES-256
            _iv = GetBytes(ivString, 16);   // 128 bits
        }

        public string Decrypt(string encryptedData)
        {
            if (string.IsNullOrEmpty(encryptedData))
                return string.Empty;

            try
            {
                byte[] cipherText = Convert.FromBase64String(encryptedData);

                using (Aes aesAlg = Aes.Create())
                {
                    aesAlg.Key = _key;
                    aesAlg.IV = _iv;

                    ICryptoTransform decryptor = aesAlg.CreateDecryptor(aesAlg.Key, aesAlg.IV);

                    using (MemoryStream msDecrypt = new MemoryStream(cipherText))
                    {
                        using (CryptoStream csDecrypt = new CryptoStream(msDecrypt, decryptor, CryptoStreamMode.Read))
                        {
                            using (StreamReader srDecrypt = new StreamReader(csDecrypt))
                            {
                                return srDecrypt.ReadToEnd();
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SaveSystem] Şifre çözme hatası (Decryption failed). Veri bozuk veya Key yanlış olabilir. Hata: {ex.Message}");
                return null;
            }
        }

        public string Encrypt(string data)
        {
            if (string.IsNullOrEmpty(data))
                return string.Empty;

            try
            {
                byte[] encrypted;

                using (Aes aesAlg = Aes.Create())
                {
                    aesAlg.Key = _key;
                    aesAlg.IV = _iv;

                    ICryptoTransform encryptor = aesAlg.CreateEncryptor(aesAlg.Key, aesAlg.IV);

                    using (MemoryStream msEncrypt = new MemoryStream())
                    {
                        using (CryptoStream csEncrypt = new CryptoStream(msEncrypt, encryptor, CryptoStreamMode.Write))
                        {
                            using (StreamWriter swEncrypt = new StreamWriter(csEncrypt))
                            {
                                swEncrypt.Write(data);
                            }
                            encrypted = msEncrypt.ToArray();
                        }
                    }
                }

                return Convert.ToBase64String(encrypted);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SaveSystem] Şifreleme hatası (Encryption failed). Hata: {ex.Message}");
                return null;
            }
        }

        private byte[] GetBytes(string str, int length)
        {
            byte[] bytes = new byte[length];
            byte[] stringBytes = Encoding.UTF8.GetBytes(str);
            Array.Copy(stringBytes, bytes, Math.Min(stringBytes.Length, length));
            return bytes;
        }
    }
}
