using System;

namespace SaveSystem.Data
{
    /// <summary>
    /// Kayıt dosyasının hesap sahipliği, revizyon ve senkronizasyon bilgisini tutar (B02).
    /// </summary>
    public interface ISaveMetadata
    {
        string OwnerPlayerId { get; set; }
        long Revision { get; set; }
        DateTime LastModifiedUtc { get; set; }
        DateTime LastSyncedUtc { get; set; }
        bool PendingCloudSync { get; set; }
    }
}
