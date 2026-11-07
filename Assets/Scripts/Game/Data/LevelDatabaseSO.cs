using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Data
{
    /// <summary>
    /// Oyundaki tüm seviyelere (Level 1 - 100) ait GameplayData ScriptableObject varlıklarını
    /// merkezi bir koleksiyonda toplayan veritabanı ScriptableObject sınıfı.
    /// İndeks, seviye numarası veya seviye adına göre hızlı sorgulama ve erişim sağlar.
    /// </summary>
    [CreateAssetMenu(fileName = "LevelDatabase", menuName = "Game/Data/Level Database")]
    public class LevelDatabaseSO : ScriptableObject
    {
        [Tooltip("Veritabanına kayıtlı tüm seviyelerin GameplayData listesi (Sıralı).")]
        [SerializeField] private List<GameplayData> levels = new List<GameplayData>();

        public IReadOnlyList<GameplayData> Levels => levels;
        public int LevelCount => levels != null ? levels.Count : 0;

        /// <summary>
        /// 0-tabanlı liste indeksine göre seviye verisini döner.
        /// </summary>
        public GameplayData GetLevelByIndex(int index)
        {
            if (levels == null || levels.Count == 0)
            {
                Debug.LogWarning($"[{nameof(LevelDatabaseSO)}] Veritabanında kayıtlı seviye bulunamadı!");
                return null;
            }

            if (index < 0 || index >= levels.Count)
            {
                Debug.LogWarning($"[{nameof(LevelDatabaseSO)}] Geçersiz seviye indeksi: {index}. Toplam seviye sayısı: {levels.Count}");
                return null;
            }

            return levels[index];
        }

        /// <summary>
        /// 1-tabanlı seviye numarasına göre (1 = 1. Seviye) seviye verisini döner.
        /// </summary>
        public GameplayData GetLevelByNumber(int levelNumber)
        {
            return GetLevelByIndex(levelNumber - 1);
        }

        /// <summary>
        /// Seviye adına veya GameplayId değerine göre (büyük/küçük harf duyarsız) seviye verisini döner.
        /// </summary>
        public GameplayData GetLevelByName(string levelNameOrId)
        {
            if (string.IsNullOrEmpty(levelNameOrId) || levels == null)
                return null;

            string searchKey = levelNameOrId.Trim();

            for (int i = 0; i < levels.Count; i++)
            {
                GameplayData data = levels[i];
                if (data == null) continue;

                // 1. GameplayId tam eşleşmesi
                if (!string.IsNullOrEmpty(data.GameplayId) && data.GameplayId.Equals(searchKey, StringComparison.OrdinalIgnoreCase))
                {
                    return data;
                }

                // 2. Asset adı tam eşleşmesi (örn: "GameplayData_Level01")
                if (data.name.Equals(searchKey, StringComparison.OrdinalIgnoreCase))
                {
                    return data;
                }

                // 3. Kısmi eşleşme (örn: "Level_01" -> "Level_01_Green_Outskirts")
                if (!string.IsNullOrEmpty(data.GameplayId) && data.GameplayId.IndexOf(searchKey, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return data;
                }
            }

            Debug.LogWarning($"[{nameof(LevelDatabaseSO)}] '{levelNameOrId}' adıyla eşleşen seviye verisi bulunamadı!");
            return null;
        }

        /// <summary>
        /// Verilen seviyenin veritabanındaki 0-tabanlı indeksini döner. Bulunamazsa -1 döner.
        /// </summary>
        public int GetIndexOfLevel(GameplayData data)
        {
            if (data == null || levels == null) return -1;
            return levels.IndexOf(data);
        }

        /// <summary>
        /// Veritabanındaki seviye listesini topluca günceller.
        /// </summary>
        public void SetLevels(IEnumerable<GameplayData> newLevels)
        {
            levels.Clear();
            if (newLevels != null)
            {
                levels.AddRange(newLevels);
            }
        }
    }
}

