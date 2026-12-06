using System;
using System.Threading.Tasks;
using UnityEngine;

#if FIREBASE_ENABLED
using Firebase.Database;
#endif

namespace SaveSystem.Cloud
{
    public class FirebaseRealtimeSyncService : ICloudSyncService
    {
        public async Task<string> DownloadSaveAsync(string userId, string saveName)
        {
            if (string.IsNullOrEmpty(userId)) return null;

#if FIREBASE_ENABLED
            try
            {
                var dbRef = FirebaseDatabase.DefaultInstance.GetReference($"users/{userId}/saves/{saveName}");
                var snapshot = await dbRef.GetValueAsync();

                if (snapshot != null && snapshot.Exists)
                {
                    return snapshot.Value.ToString();
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"[CloudSync] Firebase'den veri çekilemedi: {ex.Message}");
                throw;
            }
#else
            Debug.LogWarning("[CloudSync] FIREBASE_ENABLED tanımlı değil. Cloud'dan veri çekilemiyor.");
            await Task.Yield();
#endif
            return null;
        }

        public async Task<bool> UploadSaveAsync(string userId, string saveName, string encryptedContent)
        {
            if (string.IsNullOrEmpty(userId)) return false;

#if FIREBASE_ENABLED
            try
            {
                var dbRef = FirebaseDatabase.DefaultInstance.GetReference($"users/{userId}/saves/{saveName}");
                await dbRef.SetValueAsync(encryptedContent);
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[CloudSync] Firebase'e veri yüklenemedi: {ex.Message}");
                return false;
            }
#else
            Debug.LogWarning("[CloudSync] FIREBASE_ENABLED tanımlı değil. Cloud'a veri yüklenemiyor.");
            return await Task.FromResult(false);
#endif
        }

        public async Task<bool> DeleteUserAccountDataAsync(string userId)
        {
            if (string.IsNullOrEmpty(userId)) return true;

#if FIREBASE_ENABLED
            try
            {
                var dbRef = FirebaseDatabase.DefaultInstance.GetReference($"users/{userId}");
                await dbRef.RemoveValueAsync();
                Debug.Log($"[CloudSync] Firebase Realtime Database üzerindeki kullanıcı verileri silindi: users/{userId}");
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[CloudSync] Firebase kullanıcı verileri silinemedi (users/{userId}): {ex.Message}");
                return false;
            }
#else
            await Task.Yield();
            return true;
#endif
        }
    }
}
