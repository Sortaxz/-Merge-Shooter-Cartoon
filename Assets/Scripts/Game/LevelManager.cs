using System;
using System.Collections.Generic;
using UnityEngine;
using Game.Data;

namespace Game
{
    /// <summary>
    /// Seviye veritabanını (LevelDatabaseSO) bünyesinde tutan ve oyun akışında ihtiyaç duyulan
    /// seviye verilerini (GameplayData) seviye indeksi veya seviye adı/ID'si üzerinden sağlayan yönetici sınıf.
    /// Singleton deseniyle global erişim sunar ve GameManager ile doğrudan entegre çalışır.
    /// </summary>
    [DisallowMultipleComponent]
    public class LevelManager : MonoBehaviour
    {
        public static LevelManager Instance { get; private set; }

        [Header("Level Veritabanı")]
        [Tooltip("Oyundaki tüm seviyelerin GameplayData verilerini barındıran LevelDatabase ScriptableObject.")]
        [SerializeField] private LevelDatabaseSO levelDatabase;

        [Header("Çalışma Zamanı Ayarları")]
        [Tooltip("Mevcut seçili seviye indeksi (0-tabanlı).")]
        [SerializeField] private int currentLevelIndex = 0;

        #region Events
        public event Action<GameplayData> OnLevelDataChanged;
        public event Action<int, GameplayData> OnLevelLoaded;
        #endregion

        public LevelDatabaseSO LevelDatabase
        {
            get => levelDatabase;
            set => levelDatabase = value;
        }

        public int CurrentLevelIndex => currentLevelIndex;
        public int CurrentLevelNumber => currentLevelIndex + 1;
        public int TotalLevelCount => levelDatabase != null ? levelDatabase.LevelCount : 0;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            EnsureDatabaseLoaded();
        }

        /// <summary>
        /// Eğer inspector'dan atanmamışsa Resources içerisinden LevelDatabase'i otomatik bulup bağlar.
        /// </summary>
        public void EnsureDatabaseLoaded()
        {
            if (levelDatabase == null)
            {
                levelDatabase = Resources.Load<LevelDatabaseSO>("ScriptableObjects/LevelDatabase");
                if (levelDatabase == null)
                {
                    levelDatabase = Resources.Load<LevelDatabaseSO>("ScriptableObjects/Levels/LevelDatabase");
                }
            }
        }

        /// <summary>
        /// 0-tabanlı seviye indeksine göre (0 = 1. Seviye) GameplayData döner.
        /// </summary>
        public GameplayData GetLevelByIndex(int index)
        {
            EnsureDatabaseLoaded();
            if (levelDatabase != null)
            {
                return levelDatabase.GetLevelByIndex(index);
            }

            // Fallback: Resources altından doğrudan yükleme dene
            return Resources.Load<GameplayData>($"ScriptableObjects/Levels/GameplayData_Level{index + 1:D02}");
        }

        /// <summary>
        /// 1-tabanlı seviye numarasına göre (1 = 1. Seviye) GameplayData döner.
        /// </summary>
        public GameplayData GetLevelByNumber(int levelNumber)
        {
            return GetLevelByIndex(levelNumber - 1);
        }

        /// <summary>
        /// Seviye adına veya GameplayId değerine göre GameplayData döner.
        /// </summary>
        public GameplayData GetLevelByName(string levelNameOrId)
        {
            EnsureDatabaseLoaded();
            if (levelDatabase != null)
            {
                return levelDatabase.GetLevelByName(levelNameOrId);
            }

            return null;
        }

        /// <summary>
        /// Belirtilen indeksli seviyeyi geçerli seviye olarak seçer ve verisini döner.
        /// </summary>
        public GameplayData SelectLevelByIndex(int index)
        {
            GameplayData data = GetLevelByIndex(index);
            if (data != null)
            {
                currentLevelIndex = index;
                OnLevelDataChanged?.Invoke(data);
                OnLevelLoaded?.Invoke(index, data);
            }
            return data;
        }

        /// <summary>
        /// Belirtilen seviye numarasına (1-tabanlı) göre seviyeyi seçer ve verisini döner.
        /// </summary>
        public GameplayData SelectLevelByNumber(int levelNumber)
        {
            return SelectLevelByIndex(levelNumber - 1);
        }

        /// <summary>
        /// Belirtilen ada göre seviyeyi seçer ve verisini döner.
        /// </summary>
        public GameplayData SelectLevelByName(string levelNameOrId)
        {
            GameplayData data = GetLevelByName(levelNameOrId);
            if (data != null)
            {
                if (levelDatabase != null)
                {
                    int idx = levelDatabase.GetIndexOfLevel(data);
                    if (idx >= 0) currentLevelIndex = idx;
                }
                OnLevelDataChanged?.Invoke(data);
                OnLevelLoaded?.Invoke(currentLevelIndex, data);
            }
            return data;
        }

        /// <summary>
        /// Bir sonraki seviyeye geçer ve verisini döner.
        /// </summary>
        public GameplayData NextLevel()
        {
            return SelectLevelByIndex(currentLevelIndex + 1);
        }
    }
}

