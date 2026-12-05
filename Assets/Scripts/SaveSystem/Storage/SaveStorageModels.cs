using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;

namespace SaveSystem.Storage
{
    public enum SaveLoadStatus
    {
        None,
        Success,
        NotFound,
        RecoveredFromBackup,
        LoadedFromLocal,
        LoadedFromCloud,
        CorruptedQuarantined,
        CloudErrorFallbackToLocal,
        CloudErrorNoLocalData,
        AccountMismatch
    }

    public sealed class SaveReadResult
    {
        public string Content { get; set; }
        public SaveLoadStatus Status { get; set; } = SaveLoadStatus.NotFound;
        public string QuarantinedPath { get; set; }
        public bool WasRecoveredFromBackup { get; set; }
        public bool NeedsCloudUpload { get; set; }
        public bool HasContent => !string.IsNullOrEmpty(Content);
    }

    public sealed class SaveContentMetadata
    {
        public bool IsValid { get; set; }
        public string OwnerPlayerId { get; set; } = string.Empty;
        public long Revision { get; set; }
        public DateTime LastModifiedUtc { get; set; } = DateTime.MinValue;
        public bool PendingCloudSync { get; set; }

        public static SaveContentMetadata Invalid() => new SaveContentMetadata { IsValid = false };
    }

    public enum SaveConflictDecision
    {
        UseNone,
        UseLocal,
        UseCloud,
        UseLocalAndSyncCloud,
        UseCloudAndUpdateLocal
    }

    /// <summary>
    /// Doğrulama ve yedekten kurtarma destekleyen depolama arayüzü (B02, B04).
    /// </summary>
    public interface IValidatedSaveStorage : ISaveStorage
    {
        SaveReadResult ReadValidated(string saveName, Func<string, SaveContentMetadata> inspector);
        Task<SaveReadResult> ReadValidatedAsync(string saveName, Func<string, SaveContentMetadata> inspector);
    }

    /// <summary>
    /// Kullanıcı kimliğine göre güvenli yerel dosya adı üretir (PlayerData_{uid}).
    /// </summary>
    public static class SaveKeyHelper
    {
        private const string LocalGuestSuffix = "local";

        public static string SanitizeUserId(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
                return string.Empty;

            char[] invalidChars = Path.GetInvalidFileNameChars();
            var sb = new StringBuilder(userId.Length);

            foreach (char c in userId.Trim())
            {
                bool isInvalid = c == '/' || c == '\\' || c == '.' || c == ':' || char.IsWhiteSpace(c);
                if (!isInvalid)
                {
                    for (int i = 0; i < invalidChars.Length; i++)
                    {
                        if (c == invalidChars[i])
                        {
                            isInvalid = true;
                            break;
                        }
                    }
                }

                sb.Append(isInvalid ? '_' : c);
            }

            string sanitized = sb.ToString().Trim('_');
            return sanitized;
        }

        public static string GetScopedLocalSaveName(string baseSaveName, string userId)
        {
            if (string.IsNullOrWhiteSpace(baseSaveName))
                throw new ArgumentException("Save name cannot be null or empty.", nameof(baseSaveName));

            string sanitizedUid = SanitizeUserId(userId);
            string suffix = string.IsNullOrEmpty(sanitizedUid) ? LocalGuestSuffix : sanitizedUid;
            string expectedEnding = "_" + suffix;

            if (baseSaveName.EndsWith(expectedEnding, StringComparison.Ordinal))
                return baseSaveName;

            return $"{baseSaveName}{expectedEnding}";
        }
    }

    /// <summary>
    /// Yerel ve bulut kayıtları arasındaki çakışmaları hesap sahipliği, revizyon ve UTC zaman damgasına göre çözer (B02).
    /// </summary>
    public static class SaveConflictResolver
    {
        public static SaveConflictDecision Resolve(
            SaveContentMetadata localMeta,
            SaveContentMetadata cloudMeta,
            string activeUserId)
        {
            bool localValid = IsOwnedAndValid(localMeta, activeUserId);
            bool cloudValid = IsOwnedAndValid(cloudMeta, activeUserId);

            if (!localValid && !cloudValid)
                return SaveConflictDecision.UseNone;

            if (localValid && !cloudValid)
                return string.IsNullOrEmpty(activeUserId)
                    ? SaveConflictDecision.UseLocal
                    : SaveConflictDecision.UseLocalAndSyncCloud;

            if (!localValid && cloudValid)
                return SaveConflictDecision.UseCloudAndUpdateLocal;

            // Her iki kayıt da geçerli ve aktif kullanıcıya ait -> önce revizyon karşılaştır.
            if (localMeta.Revision > cloudMeta.Revision)
                return SaveConflictDecision.UseLocalAndSyncCloud;

            if (cloudMeta.Revision > localMeta.Revision)
                return SaveConflictDecision.UseCloudAndUpdateLocal;

            // Revizyon eşitse (ör. iki cihazda çevrimdışı eşit adım ilerleme) UTC zaman damgasına bak.
            DateTime localTime = NormalizeUtc(localMeta.LastModifiedUtc);
            DateTime cloudTime = NormalizeUtc(cloudMeta.LastModifiedUtc);

            if (localTime > cloudTime)
                return SaveConflictDecision.UseLocalAndSyncCloud;

            if (cloudTime > localTime)
                return SaveConflictDecision.UseCloudAndUpdateLocal;

            return localMeta.PendingCloudSync
                ? SaveConflictDecision.UseLocalAndSyncCloud
                : SaveConflictDecision.UseLocal;
        }

        private static bool IsOwnedAndValid(SaveContentMetadata meta, string activeUserId)
        {
            if (meta == null || !meta.IsValid)
                return false;

            if (!string.IsNullOrEmpty(activeUserId) &&
                !string.IsNullOrEmpty(meta.OwnerPlayerId) &&
                !string.Equals(meta.OwnerPlayerId, activeUserId, StringComparison.Ordinal))
            {
                return false;
            }

            return true;
        }

        private static DateTime NormalizeUtc(DateTime dt)
        {
            if (dt == DateTime.MinValue)
                return DateTime.MinValue;

            return dt.Kind == DateTimeKind.Utc ? dt : dt.ToUniversalTime();
        }
    }
}
