using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace SaveSystem.Storage
{
    /// <summary>
    /// Atomik dosya yazma, .bak yedeğinden otomatik kurtarma ve bozuk kayıtları karantinaya alma
    /// özelliklerine sahip yerel disk depolama katmanı (B04).
    /// </summary>
    public class DiskSaveStorage : IValidatedSaveStorage
    {
        public static bool SuppressErrorLogs { get; set; }

        private const string QuarantineFolderName = "quarantine";

        private readonly string _basePath;
        private readonly object _ioLock = new object();

        public DiskSaveStorage(string customPath = null)
        {
            _basePath = string.IsNullOrEmpty(customPath)
                ? Application.persistentDataPath
                : customPath;
        }

        public string BasePath => _basePath;

        public string GetFilePath(string saveName)
        {
            return Path.Combine(_basePath, $"{saveName}.save");
        }

        public string GetBackupFilePath(string saveName)
        {
            return Path.Combine(_basePath, $"{saveName}.save.bak");
        }

        public string GetQuarantineDirectoryPath()
        {
            return Path.Combine(_basePath, QuarantineFolderName);
        }

        private string GetUniqueTempFilePath(string saveName)
        {
            return Path.Combine(_basePath, $"{saveName}.{Guid.NewGuid():N}.save.tmp");
        }

        public void Delete(string saveName)
        {
            if (string.IsNullOrEmpty(saveName)) return;

            lock (_ioLock)
            {
                TryDeleteFile(GetFilePath(saveName));
                TryDeleteFile(GetBackupFilePath(saveName));

                // İlgili saveName'e ait yarım kalmış .tmp veya karantina dosyalarını da temizle
                try
                {
                    if (Directory.Exists(_basePath))
                    {
                        foreach (string tmp in Directory.GetFiles(_basePath, $"{saveName}.*.save.tmp"))
                        {
                            TryDeleteFile(tmp);
                        }
                    }

                    string quarantineDir = GetQuarantineDirectoryPath();
                    if (Directory.Exists(quarantineDir))
                    {
                        foreach (string corrupt in Directory.GetFiles(quarantineDir, $"{saveName}_*.corrupt"))
                        {
                            TryDeleteFile(corrupt);
                        }
                    }
                }
                catch
                {
                    // Temizlik hatası ana silme akışını engellememeli
                }
            }
        }

        public bool Exists(string saveName)
        {
            if (string.IsNullOrEmpty(saveName)) return false;

            lock (_ioLock)
            {
                return File.Exists(GetFilePath(saveName)) || File.Exists(GetBackupFilePath(saveName));
            }
        }

        public string Read(string saveName)
        {
            SaveReadResult result = ReadValidated(saveName, DefaultNonEmptyInspector);
            return result.Content;
        }

        public Task<string> ReadAsync(string saveName)
        {
            return Task.Run(() => Read(saveName));
        }

        public SaveReadResult ReadValidated(string saveName, Func<string, SaveContentMetadata> inspector)
        {
            if (string.IsNullOrEmpty(saveName))
            {
                return new SaveReadResult { Status = SaveLoadStatus.NotFound };
            }

            inspector = inspector ?? DefaultNonEmptyInspector;

            lock (_ioLock)
            {
                string primaryPath = GetFilePath(saveName);
                string backupPath = GetBackupFilePath(saveName);
                string quarantinedPrimaryPath = null;
                bool primaryExisted = File.Exists(primaryPath);

                // 1. Önce ana dosyayı oku ve doğrula
                if (primaryExisted)
                {
                    if (TryReadAndValidate(primaryPath, inspector, out string primaryContent, out string primaryError))
                    {
                        return new SaveReadResult
                        {
                            Content = primaryContent,
                            Status = SaveLoadStatus.LoadedFromLocal
                        };
                    }

                    Debug.LogWarning($"[DiskSaveStorage] Ana kayıt dosyası bozuk veya okunamadı ({saveName}): {primaryError}. Karantinaya alınıp .bak yedeği denenecek.");
                    quarantinedPrimaryPath = QuarantineFile(primaryPath, saveName, "primary");
                }

                // 2. Ana dosya eksik veya bozuksa .bak yedeğinden kurtarmayı dene
                if (File.Exists(backupPath))
                {
                    if (TryReadAndValidate(backupPath, inspector, out string backupContent, out string backupError))
                    {
                        Debug.LogWarning($"[DiskSaveStorage] '{saveName}' kaydı .bak yedeğinden başarıyla kurtarıldı.");
                        TryRestorePrimaryFromContent(saveName, primaryPath, backupContent);

                        return new SaveReadResult
                        {
                            Content = backupContent,
                            Status = SaveLoadStatus.RecoveredFromBackup,
                            WasRecoveredFromBackup = true,
                            QuarantinedPath = quarantinedPrimaryPath
                        };
                    }

                    if (!SuppressErrorLogs)
                    {
                        Debug.LogError($"[DiskSaveStorage] '{saveName}' için .bak yedeği de bozuk: {backupError}. Yedek karantinaya alınıyor.");
                    }
                    string quarantinedBackupPath = QuarantineFile(backupPath, saveName, "backup");

                    return new SaveReadResult
                    {
                        Content = null,
                        Status = SaveLoadStatus.CorruptedQuarantined,
                        QuarantinedPath = quarantinedPrimaryPath ?? quarantinedBackupPath
                    };
                }

                // 3. Yedek yok: ana dosya bozuktuysa CorruptedQuarantined, hiç yoktuysa NotFound
                if (primaryExisted)
                {
                    return new SaveReadResult
                    {
                        Content = null,
                        Status = SaveLoadStatus.CorruptedQuarantined,
                        QuarantinedPath = quarantinedPrimaryPath
                    };
                }

                return new SaveReadResult
                {
                    Content = null,
                    Status = SaveLoadStatus.NotFound
                };
            }
        }

        public Task<SaveReadResult> ReadValidatedAsync(string saveName, Func<string, SaveContentMetadata> inspector)
        {
            return Task.Run(() => ReadValidated(saveName, inspector));
        }

        public void Write(string saveName, string content)
        {
            if (string.IsNullOrEmpty(saveName))
                throw new ArgumentException("Save name cannot be null or empty.", nameof(saveName));

            if (content == null)
                throw new ArgumentNullException(nameof(content));

            lock (_ioLock)
            {
                AtomicWriteInternal(saveName, content);
            }
        }

        public Task WriteAsync(string saveName, string content)
        {
            return Task.Run(() => Write(saveName, content));
        }

        private void AtomicWriteInternal(string saveName, string content)
        {
            Directory.CreateDirectory(_basePath);

            string primaryPath = GetFilePath(saveName);
            string backupPath = GetBackupFilePath(saveName);
            string tempPath = GetUniqueTempFilePath(saveName);

            try
            {
                // 1. Benzersiz geçici dosyaya yaz ve diske fiziksel olarak flush et (write-through)
                WriteAllTextFlushed(tempPath, content);

                // 2. Ana dosya varsa atomik File.Replace ile ana->.bak ve temp->ana geçişini yap
                if (File.Exists(primaryPath))
                {
                    try
                    {
                        File.Replace(tempPath, primaryPath, backupPath, ignoreMetadataErrors: true);
                    }
                    catch (PlatformNotSupportedException)
                    {
                        FallbackReplace(tempPath, primaryPath, backupPath);
                    }
                    catch (IOException)
                    {
                        FallbackReplace(tempPath, primaryPath, backupPath);
                    }
                }
                else
                {
                    File.Move(tempPath, primaryPath);
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"[DiskSaveStorage] Diske atomik yazma başarısız ({saveName}): {ex.Message}");
                throw;
            }
            finally
            {
                TryDeleteFile(tempPath);
            }
        }

        private void FallbackReplace(string tempPath, string primaryPath, string backupPath)
        {
            string backupTempPath = $"{backupPath}.{Guid.NewGuid():N}.tmp";
            try
            {
                if (File.Exists(primaryPath))
                {
                    File.Copy(primaryPath, backupTempPath, true);
                    TryDeleteFile(backupPath);
                    File.Move(backupTempPath, backupPath);
                    File.Delete(primaryPath);
                }

                File.Move(tempPath, primaryPath);
            }
            finally
            {
                TryDeleteFile(backupTempPath);
            }
        }

        private void TryRestorePrimaryFromContent(string saveName, string primaryPath, string content)
        {
            string restoreTemp = GetUniqueTempFilePath(saveName + "_restore");
            try
            {
                Directory.CreateDirectory(_basePath);
                WriteAllTextFlushed(restoreTemp, content);

                if (File.Exists(primaryPath))
                {
                    File.Delete(primaryPath);
                }

                File.Move(restoreTemp, primaryPath);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[DiskSaveStorage] Kurtarılan yedek ana dosyaya geri yazılamadı ({saveName}): {ex.Message}");
            }
            finally
            {
                TryDeleteFile(restoreTemp);
            }
        }

        private string QuarantineFile(string sourcePath, string saveName, string tag)
        {
            if (!File.Exists(sourcePath))
                return null;

            try
            {
                string quarantineDir = GetQuarantineDirectoryPath();
                Directory.CreateDirectory(quarantineDir);

                string timestamp = DateTime.UtcNow.ToString("yyyyMMdd_HHmmss_fff");
                string quarantineFileName = $"{saveName}_{tag}_{timestamp}_{Guid.NewGuid():N}.corrupt";
                string destinationPath = Path.Combine(quarantineDir, quarantineFileName);

                File.Move(sourcePath, destinationPath);
                Debug.LogWarning($"[DiskSaveStorage] Bozuk kayıt karantinaya taşındı: {destinationPath}");
                return destinationPath;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[DiskSaveStorage] Bozuk dosya karantinaya taşınamadı ({sourcePath}): {ex.Message}");
                return null;
            }
        }

        private static bool TryReadAndValidate(
            string filePath,
            Func<string, SaveContentMetadata> inspector,
            out string content,
            out string errorReason)
        {
            content = null;
            errorReason = null;

            try
            {
                content = File.ReadAllText(filePath, Encoding.UTF8);
            }
            catch (Exception ex)
            {
                errorReason = $"Dosya okuma hatası: {ex.Message}";
                return false;
            }

            if (string.IsNullOrWhiteSpace(content))
            {
                errorReason = "Dosya içeriği boş.";
                content = null;
                return false;
            }

            try
            {
                SaveContentMetadata meta = inspector(content);
                if (meta == null || !meta.IsValid)
                {
                    errorReason = "İçerik doğrulaması (şifre çözme/bütünlük/JSON) başarısız.";
                    content = null;
                    return false;
                }

                return true;
            }
            catch (Exception ex)
            {
                errorReason = $"Doğrulama istisnası: {ex.Message}";
                content = null;
                return false;
            }
        }

        private static void WriteAllTextFlushed(string path, string content)
        {
            byte[] bytes = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false).GetBytes(content);
            using (var fs = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None, 4096, FileOptions.WriteThrough))
            {
                fs.Write(bytes, 0, bytes.Length);
                fs.Flush(flushToDisk: true);
            }
        }

        private static SaveContentMetadata DefaultNonEmptyInspector(string content)
        {
            return new SaveContentMetadata
            {
                IsValid = !string.IsNullOrWhiteSpace(content)
            };
        }

        private static void TryDeleteFile(string path)
        {
            try
            {
                if (!string.IsNullOrEmpty(path) && File.Exists(path))
                {
                    File.Delete(path);
                }
            }
            catch
            {
                // Temizlik hatası ana akışı kırmamalı
            }
        }
    }
}
