using System;
using System.Threading.Tasks;
using SaveSystem.Cloud;
using UnityEngine;

namespace SaveSystem.Storage
{
    /// <summary>
    /// Decorator pattern kullanılarak mevcut Local Storage'ı (DiskSaveStorage) sarmalar (wrap eder).
    /// Diske yazarken aynı zamanda Cloud'a da yükler. 
    /// Okurken önce Cloud'a bakar, bulursa lokali günceller.
    /// </summary>
    public class CloudSyncStorage : ISaveStorage
    {
        private readonly ISaveStorage _localStorage;
        private readonly ICloudSyncService _cloudService;
        private readonly Func<string> _userIdProvider;

        public CloudSyncStorage(ISaveStorage localStorage, ICloudSyncService cloudService, Func<string> userIdProvider)
        {
            _localStorage = localStorage ?? throw new ArgumentNullException(nameof(localStorage));
            _cloudService = cloudService ?? throw new ArgumentNullException(nameof(cloudService));
            _userIdProvider = userIdProvider ?? throw new ArgumentNullException(nameof(userIdProvider));
        }

        public void Delete(string saveName)
        {
            _localStorage.Delete(saveName);
            // İsteğe bağlı: Cloud'dan da silme isteği atılabilir (şu anlık sadece local siliniyor)
        }

        public bool Exists(string saveName)
        {
            // Senkron Exists işlemi sadece lokali kontrol eder
            return _localStorage.Exists(saveName);
        }

        public string Read(string saveName)
        {
            // Senkron okuma sadece lokalden yapılır (Cloud işlemleri her zaman asenkrondur)
            return _localStorage.Read(saveName);
        }

        public void Write(string saveName, string content)
        {
            // Senkron yazma (Örn: OnApplicationQuit sırasında)
            _localStorage.Write(saveName, content);
            
            // Fire and forget (Asenkron olarak cloud'a yolla, beklemeye gerek yok)
            string userId = _userIdProvider();
            if (!string.IsNullOrEmpty(userId))
            {
                _ = _cloudService.UploadSaveAsync(userId, saveName, content);
            }
        }

        public async Task<string> ReadAsync(string saveName)
        {
            string userId = _userIdProvider();
            
            // Kullanıcı giriş yapmışsa önce cloud'dan en güncel veriyi çekmeyi dene
            if (!string.IsNullOrEmpty(userId))
            {
                string cloudContent = await _cloudService.DownloadSaveAsync(userId, saveName);
                if (!string.IsNullOrEmpty(cloudContent))
                {
                    Debug.Log($"[CloudSyncStorage] {saveName} verisi Cloud'dan başarıyla çekildi. Local dosya güncelleniyor.");
                    // Cloud'dan gelen veriyle cihazdaki save'i eşitle
                    await _localStorage.WriteAsync(saveName, cloudContent);
                    return cloudContent;
                }
            }

            Debug.Log($"[CloudSyncStorage] {saveName} verisi lokal diskten okunuyor.");
            return await _localStorage.ReadAsync(saveName);
        }

        public async Task WriteAsync(string saveName, string content)
        {
            // Önce cihaza güvenli bir şekilde kaydet (Atomic save vb.)
            await _localStorage.WriteAsync(saveName, content);

            // Sonra buluta yedekle
            string userId = _userIdProvider();
            if (!string.IsNullOrEmpty(userId))
            {
                bool uploaded = await _cloudService.UploadSaveAsync(userId, saveName, content);
                if (uploaded)
                {
                    Debug.Log($"[CloudSyncStorage] {saveName} başarıyla Cloud'a (Firebase) yüklendi.");
                }
            }
        }
    }
}
