using System;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;

namespace SaveSystem.Storage
{
    public class DiskSaveStorage : ISaveStorage
    {
        private readonly string _basePath;

        public DiskSaveStorage(string customPath = null)
        {
            _basePath = string.IsNullOrEmpty(customPath) 
                ? Application.persistentDataPath 
                : customPath;
        }

        private string GetFilePath(string saveName)
        {
            return Path.Combine(_basePath, $"{saveName}.save");
        }

        private string GetTempFilePath(string saveName)
        {
            return Path.Combine(_basePath, $"{saveName}.save.tmp");
        }

        private string GetBackupFilePath(string saveName)
        {
            return Path.Combine(_basePath, $"{saveName}.save.bak");
        }

        public void Delete(string saveName)
        {
            string path = GetFilePath(saveName);
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }

        public bool Exists(string saveName)
        {
            return File.Exists(GetFilePath(saveName));
        }

        public string Read(string saveName)
        {
            string path = GetFilePath(saveName);
            if (!File.Exists(path))
            {
                return null;
            }

            try
            {
                return File.ReadAllText(path);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SaveSystem] Diske okuma işlemi başarısız: {saveName}: {ex.Message}");
                string backupPath = GetBackupFilePath(saveName);
                if (File.Exists(backupPath))
                {
                    Debug.LogWarning($"[SaveSystem] Backup dosyasından yükleme deneniyor: {saveName}");
                    return File.ReadAllText(backupPath);
                }
                return null;
            }
        }

        public async Task<string> ReadAsync(string saveName)
        {
            string path = GetFilePath(saveName);
            if (!File.Exists(path))
            {
                return null;
            }

            try
            {
                using (StreamReader reader = new StreamReader(path))
                {
                    return await reader.ReadToEndAsync();
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SaveSystem] Diske asenkron okuma işlemi başarısız: {saveName}: {ex.Message}");
                string backupPath = GetBackupFilePath(saveName);
                if (File.Exists(backupPath))
                {
                    Debug.LogWarning($"[SaveSystem] Backup dosyasından yükleme deneniyor: {saveName}");
                    using (StreamReader reader = new StreamReader(backupPath))
                    {
                        return await reader.ReadToEndAsync();
                    }
                }
                return null;
            }
        }

        public void Write(string saveName, string content)
        {
            string path = GetFilePath(saveName);
            string tempPath = GetTempFilePath(saveName);
            string backupPath = GetBackupFilePath(saveName);

            try
            {
                // Write to temp file first (Atomic Save)
                File.WriteAllText(tempPath, content);

                // If original exists, backup it up
                if (File.Exists(path))
                {
                    File.Copy(path, backupPath, true);
                }

                // Replace main file with temp
                File.Copy(tempPath, path, true);
                
                // Cleanup temp
                File.Delete(tempPath);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SaveSystem] Diske yazma işlemi başarısız: {saveName}: {ex.Message}");
                throw;
            }
        }

        public async Task WriteAsync(string saveName, string content)
        {
            string path = GetFilePath(saveName);
            string tempPath = GetTempFilePath(saveName);
            string backupPath = GetBackupFilePath(saveName);

            try
            {
                using (StreamWriter writer = new StreamWriter(tempPath))
                {
                    await writer.WriteAsync(content);
                }

                if (File.Exists(path))
                {
                    File.Copy(path, backupPath, true);
                }

                File.Copy(tempPath, path, true);
                File.Delete(tempPath);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SaveSystem] Diske asenkron yazma işlemi başarısız: {saveName}: {ex.Message}");
                throw;
            }
        }
    }
}
