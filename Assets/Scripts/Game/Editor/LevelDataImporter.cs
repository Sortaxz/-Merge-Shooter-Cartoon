#if UNITY_EDITOR
using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using Game.Data;

namespace Game.Editor
{
    /// <summary>
    /// LEVELS_100_MASTER_DATA.json dosyasındaki 100 seviyelik veriyi
    /// Unity içerisinde GameplayData ScriptableObject varlıklarına (.asset) dönüştüren editör aracı.
    /// Unity menüsünden 'Tools/Merge Shooter/100 Seviye Verilerini Oyuna Aktar' tıklanarak tek tıkla çalıştırılabilir.
    /// </summary>
    public static class LevelDataImporter
    {
        [MenuItem("Tools/Merge Shooter/100 Seviye Verilerini Oyuna Aktar (Import All 100 Levels)")]
        public static void ImportAll100Levels()
        {
            string jsonPath = Path.Combine(Directory.GetCurrentDirectory(), "LEVELS_100_MASTER_DATA.json");
            if (!File.Exists(jsonPath))
            {
                EditorUtility.DisplayDialog("Hata", "LEVELS_100_MASTER_DATA.json dosyası proje ana dizininde bulunamadı!", "Tamam");
                return;
            }

            string jsonText = File.ReadAllText(jsonPath);
            MasterDataWrapper wrapper = JsonUtility.FromJson<MasterDataWrapper>(jsonText);

            if (wrapper == null || wrapper.levels == null || wrapper.levels.Length == 0)
            {
                EditorUtility.DisplayDialog("Hata", "JSON verisi çözümlenemedi veya seviye listesi boş!", "Tamam");
                return;
            }

            string targetFolder = "Assets/Resources/ScriptableObjects/Levels";
            if (!AssetDatabase.IsValidFolder("Assets/Resources"))
            {
                AssetDatabase.CreateFolder("Assets", "Resources");
            }
            if (!AssetDatabase.IsValidFolder("Assets/Resources/ScriptableObjects"))
            {
                AssetDatabase.CreateFolder("Assets/Resources", "ScriptableObjects");
            }
            if (!AssetDatabase.IsValidFolder(targetFolder))
            {
                AssetDatabase.CreateFolder("Assets/Resources/ScriptableObjects", "Levels");
            }

            // Prefab ve SO cache
            GameObject[] monsterPrefabs = new GameObject[11];
            EnemyDataSO[] monsterSOs = new EnemyDataSO[11];
            GameObject[] towerPrefabs = new GameObject[11];
            TowerDataSO[] towerSOs = new TowerDataSO[11];

            for (int i = 1; i <= 10; i++)
            {
                monsterPrefabs[i] = Resources.Load<GameObject>($"Prefabs/Monsters/Monster{i:D02}_Prefab");
                monsterSOs[i] = Resources.Load<EnemyDataSO>($"ScriptableObjects/Enemies/EnemyData_{i:D02}");
                towerPrefabs[i] = Resources.Load<GameObject>($"Prefabs/Towers/Tower{i}_Prefab");
                towerSOs[i] = Resources.Load<TowerDataSO>($"ScriptableObjects/Towers/TowerData_{i:D02}");
            }

            int count = 0;
            try
            {
                for (int l = 0; l < wrapper.levels.Length; l++)
                {
                    LevelEntry entry = wrapper.levels[l];
                    string assetPath = $"{targetFolder}/GameplayData_Level{entry.level:D02}.asset";

                    GameplayData levelAsset = AssetDatabase.LoadAssetAtPath<GameplayData>(assetPath);
                    bool isNew = false;
                    if (levelAsset == null)
                    {
                        levelAsset = ScriptableObject.CreateInstance<GameplayData>();
                        isNew = true;
                    }

                    levelAsset.GameplayId = entry.gameplayId;
                    levelAsset.TowerCount = entry.towers != null ? entry.towers.Length : 0;
                    levelAsset.EnemyCount = entry.enemies != null ? entry.enemies.Length : 0;

                    int defTower = entry.towers != null && entry.towers.Length > 0 ? entry.towers[0].tier : 1;
                    int defMonster = entry.enemies != null && entry.enemies.Length > 0 ? entry.enemies[0].monsterTier : 1;

                    levelAsset.DefaultTowerPrefab = towerPrefabs[Mathf.Clamp(defTower, 1, 10)];
                    levelAsset.DefaultTowerDataSO = towerSOs[Mathf.Clamp(defTower, 1, 10)];
                    levelAsset.DefaultEnemyPrefab = monsterPrefabs[Mathf.Clamp(defMonster, 1, 10)];
                    levelAsset.DefaultEnemyDataSO = monsterSOs[Mathf.Clamp(defMonster, 1, 10)];

                    levelAsset.Towers.Clear();
                    if (entry.towers != null)
                    {
                        for (int t = 0; t < entry.towers.Length; t++)
                        {
                            int tier = Mathf.Clamp(entry.towers[t].tier, 1, 10);
                            TowerSpawnData tsd = new TowerSpawnData(
                                towerPrefabs[tier],
                                towerSOs[tier],
                                Vector3.zero,
                                entry.towers[t].gridSlotIndex
                            );
                            levelAsset.Towers.Add(tsd);
                        }
                    }

                    levelAsset.Enemies.Clear();
                    if (entry.enemies != null)
                    {
                        for (int e = 0; e < entry.enemies.Length; e++)
                        {
                            int mTier = Mathf.Clamp(entry.enemies[e].monsterTier, 1, 10);
                            EnemySpawnData esd = new EnemySpawnData(
                                monsterPrefabs[mTier],
                                monsterSOs[mTier],
                                new Vector3(0f, 0f, 12f),
                                Vector3.zero,
                                entry.enemies[e].spawnDelay
                            );
                            levelAsset.Enemies.Add(esd);
                        }
                    }

                    EditorUtility.SetDirty(levelAsset);
                    if (isNew)
                    {
                        AssetDatabase.CreateAsset(levelAsset, assetPath);
                    }

                    count++;
                    EditorUtility.DisplayProgressBar("100 Seviye Üretiliyor", $"Seviye {entry.level}/100 işleniyor...", (float)l / wrapper.levels.Length);
                }

                // LevelDatabase.asset'i de tüm seviyeleri içerecek şekilde güncelle
                string dbPath = "Assets/Resources/ScriptableObjects/LevelDatabase.asset";
                LevelDatabaseSO dbAsset = AssetDatabase.LoadAssetAtPath<LevelDatabaseSO>(dbPath);
                if (dbAsset == null)
                {
                    dbAsset = ScriptableObject.CreateInstance<LevelDatabaseSO>();
                    AssetDatabase.CreateAsset(dbAsset, dbPath);
                }
                List<GameplayData> allLevels = new List<GameplayData>();
                for (int l = 1; l <= wrapper.levels.Length; l++)
                {
                    GameplayData gd = AssetDatabase.LoadAssetAtPath<GameplayData>($"{targetFolder}/GameplayData_Level{l:D02}.asset");
                    if (gd != null) allLevels.Add(gd);
                }
                dbAsset.SetLevels(allLevels);
                EditorUtility.SetDirty(dbAsset);

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                EditorUtility.DisplayDialog("Başarılı", $"Toplam {count} adet Seviye (Level 01 - Level 100) ve LevelDatabase veritabanı başarıyla güncellendi!", "Harika");
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        #region Serialized JSON Models
        [Serializable]
        private class MasterDataWrapper
        {
            public LevelEntry[] levels;
        }

        [Serializable]
        private class LevelEntry
        {
            public int level;
            public string gameplayId;
            public string chapter;
            public bool isBoss;
            public bool isMiniBoss;
            public TowerEntry[] towers;
            public EnemyEntry[] enemies;
        }

        [Serializable]
        private class TowerEntry
        {
            public int tier;
            public int gridSlotIndex;
        }

        [Serializable]
        private class EnemyEntry
        {
            public int monsterTier;
            public float spawnDelay;
            public int laneIndex;
        }
        #endregion
    }
}
#endif

