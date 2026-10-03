namespace SaveSystem.Encryption
{
    public interface ISaveEncryptor
    {
        string Encrypt(string data);
        string Decrypt(string encryptedData);
    }
}
